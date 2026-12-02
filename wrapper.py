from __future__ import annotations

import subprocess
from functools import lru_cache
from pathlib import Path
from typing import Any, Sequence

from pythonnet import load

_PROJECT_ROOT = Path(__file__).resolve().parent
_PROJECT_FILE = _PROJECT_ROOT / "src" / "coordinatetool.csproj"
_ASSEMBLY_PATH = _PROJECT_ROOT / "src" / "bin" / "Debug" / "net8.0" / "coordinatetool.dll"

if not _ASSEMBLY_PATH.exists():
    subprocess.run(
        ["dotnet", "build", str(_PROJECT_FILE), "--configuration", "Debug"],
        cwd=_PROJECT_ROOT,
        check=True,
    )

if not _ASSEMBLY_PATH.exists():
    raise FileNotFoundError(f"C# assembly was not produced at {_ASSEMBLY_PATH}.")

load("coreclr")

import clr
from System import Activator, Array, Boolean, Double, Int32, Object, Single  # type: ignore[reportMissingImports]

_ASSEMBLY = clr.AddReference(str(_ASSEMBLY_PATH))


def _get_clr_type(name: str) -> Any:
    clr_type = _ASSEMBLY.GetType(name)
    if clr_type is None:
        raise LookupError(f"Type {name!r} was not found in the coordinate assembly.")
    return clr_type


_CLR_TYPES = {
    name: _get_clr_type(name)
    for name in (
        "CoordinateBuffer",
        "CoordinateView",
        "CoordinateIndexedView",
        "CoordinateOps",
        "CoordinateOps2",
        "CoordinateOps3",
        "CoordinateOps4",
        "CoordinateOps5",
    )
}


def _create_instance(type_name: str, *arguments: Any) -> Any:
    return Activator.CreateInstance(
        _CLR_TYPES[type_name],
        Array[Object](list(arguments)),
    )


@lru_cache(maxsize=None)
def _get_static_method(
    type_name: str,
    method_name: str,
    signature: tuple[str, ...],
) -> Any:
    for method in _CLR_TYPES[type_name].GetMethods():
        if not method.IsStatic or method.Name != method_name:
            continue

        parameters = method.GetParameters()
        if tuple(parameter.ParameterType.FullName for parameter in parameters) == signature:
            return method

    raise LookupError(
        f"Static method {type_name}.{method_name} with signature {signature} was not found."
    )


def _invoke_static(
    type_name: str,
    method_name: str,
    signature: tuple[str, ...],
    *arguments: Any,
) -> Any:
    method = _get_static_method(type_name, method_name, signature)
    return method.Invoke(None, Array[Object](list(arguments)))


def _managed_view(view: CoordinateView | CoordinateIndexedView) -> tuple[str, Any]:
    if isinstance(view, CoordinateView):
        return "CoordinateView", view._managed
    if isinstance(view, CoordinateIndexedView):
        return "CoordinateIndexedView", view._managed
    raise TypeError("Expected a CoordinateView or CoordinateIndexedView.")


def _single_array(values: Sequence[float]) -> Any:
    return Array[Single]([Single(value) for value in values])


def _python_floats(values: Any) -> list[float]:
    return [float(value) for value in values]


def _python_ints(values: Any) -> list[int]:
    return [int(value) for value in values]


def _python_tuple(values: Any, item_count: int) -> tuple[float, ...]:
    if isinstance(values, tuple):
        return tuple(float(value) for value in values)
    return tuple(float(getattr(values, f"Item{i}")) for i in range(1, item_count + 1))


class _Channel:
    def __init__(self, managed_channel: Any) -> None:
        self._managed = managed_channel

    def __getitem__(self, local_index: int) -> float:
        return float(self._managed[Int32(local_index)])

    def __setitem__(self, local_index: int, value: float) -> None:
        self._managed[Int32(local_index)] = Single(value)

    def __len__(self) -> int:
        return int(self._managed.Length)


class CoordinateBuffer:
    def __init__(self, size: int) -> None:
        self._managed = _create_instance("CoordinateBuffer", Int32(size))

    @property
    def size(self) -> int:
        return int(self._managed.Size)

    @property
    def count(self) -> int:
        return int(self._managed.Count)

    @property
    def x(self) -> list[float]:
        return _python_floats(self._managed.X)

    @property
    def y(self) -> list[float]:
        return _python_floats(self._managed.Y)

    @property
    def z(self) -> list[float]:
        return _python_floats(self._managed.Z)

    @property
    def m(self) -> list[float]:
        return _python_floats(self._managed.M)

    def add(self, x: float, y: float, z: float, m: float = 0.0) -> None:
        self._managed.Add(Single(x), Single(y), Single(z), Single(m))

    def remove(self, index: int) -> None:
        self._managed.Remove(Int32(index))

    def clear(self) -> None:
        self._managed.Clear()

    def is_valid(self, index: int) -> bool:
        return bool(self._managed.IsValid(Int32(index)))

    def get_coordinate(self, index: int) -> tuple[float, float, float, float]:
        return _python_tuple(self._managed.GetCoordinate(Int32(index)), 4)  # type: ignore[return-value]

    def get_snapshot(
        self,
    ) -> tuple[list[float], list[float], list[float], list[float], int]:
        snapshot = self._managed.GetSnapshot()
        return (
            _python_floats(snapshot.Item1),
            _python_floats(snapshot.Item2),
            _python_floats(snapshot.Item3),
            _python_floats(snapshot.Item4),
            int(snapshot.Item5),
        )

    def range_view(
        self,
        start_index: int,
        length: int,
        writable: bool = False,
    ) -> CoordinateView:
        return CoordinateView(self, start_index, length, writable)

    def indexed_view(
        self,
        store_indices: Sequence[int],
        writable: bool = False,
    ) -> CoordinateIndexedView:
        return CoordinateIndexedView(self, store_indices, writable)


class _View:
    def __init__(self, managed_view: Any) -> None:
        self._managed = managed_view
        self.x = _Channel(managed_view.X)
        self.y = _Channel(managed_view.Y)
        self.z = _Channel(managed_view.Z)
        self.m = _Channel(managed_view.M)

    @property
    def length(self) -> int:
        return int(self._managed.Length)

    @property
    def is_writable(self) -> bool:
        return bool(self._managed.IsWritable)

    def get_coordinate(self, local_index: int) -> tuple[float, float, float, float]:
        return _python_tuple(self._managed.GetCoordinate(Int32(local_index)), 4)  # type: ignore[return-value]

    def set_coordinate(
        self,
        local_index: int,
        x: float,
        y: float,
        z: float,
        m: float = 0.0,
    ) -> None:
        self._managed.SetCoordinate(
            Int32(local_index),
            Single(x),
            Single(y),
            Single(z),
            Single(m),
        )

    def is_valid(self, local_index: int) -> bool:
        return bool(self._managed.IsValid(Int32(local_index)))

    def get_valid_offsets(self) -> list[int]:
        return _python_ints(self._managed.GetValidOffsets())


class CoordinateView(_View):
    def __init__(
        self,
        buffer: CoordinateBuffer,
        start_index: int,
        length: int,
        writable: bool = False,
    ) -> None:
        if not isinstance(buffer, CoordinateBuffer):
            raise TypeError("buffer must be a CoordinateBuffer.")

        managed_view = _create_instance(
            "CoordinateView",
            buffer._managed,
            Int32(start_index),
            Int32(length),
            Boolean(writable),
        )
        super().__init__(managed_view)
        self._buffer = buffer

    @property
    def start_index(self) -> int:
        return int(self._managed.StartIndex)

    def get_store_index(self, local_index: int) -> int:
        return int(self._managed.GetStoreIndex(Int32(local_index)))

    def get_point_view(self, local_index: int) -> CoordinatePointView:
        return CoordinatePointView(self._managed.GetPointView(Int32(local_index)))


class CoordinateIndexedView(_View):
    def __init__(
        self,
        buffer: CoordinateBuffer,
        store_indices: Sequence[int],
        writable: bool = False,
    ) -> None:
        if not isinstance(buffer, CoordinateBuffer):
            raise TypeError("buffer must be a CoordinateBuffer.")

        indices = Array[Int32]([Int32(index) for index in store_indices])
        managed_view = _create_instance(
            "CoordinateIndexedView",
            buffer._managed,
            indices,
            Boolean(writable),
        )
        super().__init__(managed_view)
        self._buffer = buffer

    def get_store_index(self, local_index: int) -> int:
        return int(self._managed.GetStoreIndex(Int32(local_index)))

    def get_store_indices(self) -> list[int]:
        return _python_ints(self._managed.GetStoreIndices())


class CoordinatePointView:
    def __init__(self, managed_point: Any) -> None:
        self._managed = managed_point

    @property
    def index(self) -> int:
        return int(self._managed.Index)

    @property
    def x(self) -> float:
        return float(self._managed.X)

    @property
    def y(self) -> float:
        return float(self._managed.Y)

    @property
    def z(self) -> float:
        return float(self._managed.Z)

    @property
    def m(self) -> float:
        return float(self._managed.M)

    def get_coordinate(self) -> tuple[float, float, float, float]:
        return _python_tuple(self._managed.GetCoordinate(), 4)  # type: ignore[return-value]

    def delta_to(
        self,
        other: CoordinatePointView,
    ) -> tuple[float, float, float, float]:
        if not isinstance(other, CoordinatePointView):
            raise TypeError("other must be a CoordinatePointView.")
        return _python_tuple(self._managed.GetDeltaTo(other._managed), 4)  # type: ignore[return-value]

    def distance_xy_to(self, other: CoordinatePointView) -> float:
        return float(self._managed.GetDistanceXYTo(other._managed))

    def distance_xyz_to(self, other: CoordinatePointView) -> float:
        return float(self._managed.GetDistanceXYZTo(other._managed))

    def distance_xyzm_to(self, other: CoordinatePointView) -> float:
        return float(self._managed.GetDistanceXYZMTo(other._managed))


class CoordinateOps:
    @staticmethod
    def polyline_length_xy(view: CoordinateView | CoordinateIndexedView) -> float:
        view_type, managed_view = _managed_view(view)
        return float(_invoke_static(
            "CoordinateOps",
            "GetPolylineLengthXY",
            (view_type,),
            managed_view,
        ))

    @staticmethod
    def polyline_length_xyz(view: CoordinateView | CoordinateIndexedView) -> float:
        view_type, managed_view = _managed_view(view)
        return float(_invoke_static(
            "CoordinateOps",
            "GetPolylineLengthXYZ",
            (view_type,),
            managed_view,
        ))

    @staticmethod
    def cumulative_distances_xy(
        view: CoordinateView | CoordinateIndexedView,
    ) -> list[float]:
        view_type, managed_view = _managed_view(view)
        return _python_floats(_invoke_static(
            "CoordinateOps",
            "GetCumulativeDistancesXY",
            (view_type,),
            managed_view,
        ))

    @staticmethod
    def cumulative_distances_xyz(
        view: CoordinateView | CoordinateIndexedView,
    ) -> list[float]:
        view_type, managed_view = _managed_view(view)
        return _python_floats(_invoke_static(
            "CoordinateOps",
            "GetCumulativeDistancesXYZ",
            (view_type,),
            managed_view,
        ))

    @staticmethod
    def bounds_xyz(
        view: CoordinateView | CoordinateIndexedView,
    ) -> tuple[float, ...]:
        view_type, managed_view = _managed_view(view)
        return _python_tuple(_invoke_static(
            "CoordinateOps",
            "GetBoundsXYZ",
            (view_type,),
            managed_view,
        ), 6)


class CoordinateOps2:
    @staticmethod
    def signed_area(ring: CoordinateView | CoordinateIndexedView) -> float:
        ring_type, managed_ring = _managed_view(ring)
        return float(_invoke_static(
            "CoordinateOps2",
            "GetSignedArea",
            (ring_type,),
            managed_ring,
        ))

    @staticmethod
    def area(ring: CoordinateView | CoordinateIndexedView) -> float:
        ring_type, managed_ring = _managed_view(ring)
        return float(_invoke_static(
            "CoordinateOps2",
            "GetArea",
            (ring_type,),
            managed_ring,
        ))

    @staticmethod
    def winding_order(ring: CoordinateView | CoordinateIndexedView) -> str:
        ring_type, managed_ring = _managed_view(ring)
        result = _invoke_static(
            "CoordinateOps2",
            "GetWindingOrder",
            (ring_type,),
            managed_ring,
        )
        return str(result.ToString())

    @staticmethod
    def contains_point(
        ring: CoordinateView | CoordinateIndexedView,
        x: float,
        y: float,
    ) -> bool:
        ring_type, managed_ring = _managed_view(ring)
        return bool(_invoke_static(
            "CoordinateOps2",
            "ContainsPoint",
            (ring_type, "System.Double", "System.Double"),
            managed_ring,
            Double(x),
            Double(y),
        ))


class CoordinateOps3:
    @staticmethod
    def centroid(x: Sequence[float], y: Sequence[float]) -> tuple[float, float]:
        result = _invoke_static(
            "CoordinateOps3",
            "GetCentroid",
            ("System.Single[]", "System.Single[]"),
            _single_array(x),
            _single_array(y),
        )
        return _python_tuple(result, 2)  # type: ignore[return-value]

    @staticmethod
    def winding_order(x: Sequence[float], y: Sequence[float]) -> str:
        result = _invoke_static(
            "CoordinateOps3",
            "GetWindingOrder",
            ("System.Single[]", "System.Single[]"),
            _single_array(x),
            _single_array(y),
        )
        return str(result.ToString())


class CoordinateOps4:
    @staticmethod
    def closest_point_on_segment(
        x: Sequence[float],
        y: Sequence[float],
        z: Sequence[float],
        index_a: int,
        index_b: int,
        point_x: float,
        point_y: float,
        point_z: float,
    ) -> tuple[float, float, float]:
        result = _invoke_static(
            "CoordinateOps4",
            "GetClosestPointOnSegment",
            (
                "System.Single[]",
                "System.Single[]",
                "System.Single[]",
                "System.Int32",
                "System.Int32",
                "System.Double",
                "System.Double",
                "System.Double",
            ),
            _single_array(x),
            _single_array(y),
            _single_array(z),
            Int32(index_a),
            Int32(index_b),
            Double(point_x),
            Double(point_y),
            Double(point_z),
        )
        return _python_tuple(result, 3)  # type: ignore[return-value]

    @staticmethod
    def distance_squared_to_segment(
        x: Sequence[float],
        y: Sequence[float],
        z: Sequence[float],
        index_a: int,
        index_b: int,
        point_x: float,
        point_y: float,
        point_z: float,
    ) -> float:
        return float(_invoke_static(
            "CoordinateOps4",
            "GetDistanceSquaredToSegment",
            (
                "System.Single[]",
                "System.Single[]",
                "System.Single[]",
                "System.Int32",
                "System.Int32",
                "System.Double",
                "System.Double",
                "System.Double",
            ),
            _single_array(x),
            _single_array(y),
            _single_array(z),
            Int32(index_a),
            Int32(index_b),
            Double(point_x),
            Double(point_y),
            Double(point_z),
        ))

    @staticmethod
    def distance_to_segment(
        x: Sequence[float],
        y: Sequence[float],
        z: Sequence[float],
        index_a: int,
        index_b: int,
        point_x: float,
        point_y: float,
        point_z: float,
    ) -> float:
        return float(_invoke_static(
            "CoordinateOps4",
            "GetDistanceToSegment",
            (
                "System.Single[]",
                "System.Single[]",
                "System.Single[]",
                "System.Int32",
                "System.Int32",
                "System.Double",
                "System.Double",
                "System.Double",
            ),
            _single_array(x),
            _single_array(y),
            _single_array(z),
            Int32(index_a),
            Int32(index_b),
            Double(point_x),
            Double(point_y),
            Double(point_z),
        ))


class CoordinateOps5:
    @staticmethod
    def bounding_box_2d(
        view: CoordinateView | CoordinateIndexedView,
        min_x: float,
        min_y: float,
        max_x: float,
        max_y: float,
    ) -> list[int]:
        view_type, managed_view = _managed_view(view)
        return _python_ints(_invoke_static(
            "CoordinateOps5",
            "FilterByBoundingBox2D",
            (view_type,) + ("System.Double",) * 4,
            managed_view,
            Double(min_x),
            Double(min_y),
            Double(max_x),
            Double(max_y),
        ))

    @staticmethod
    def bounding_box_3d(
        view: CoordinateView | CoordinateIndexedView,
        min_x: float,
        min_y: float,
        min_z: float,
        max_x: float,
        max_y: float,
        max_z: float,
    ) -> list[int]:
        view_type, managed_view = _managed_view(view)
        return _python_ints(_invoke_static(
            "CoordinateOps5",
            "FilterByBoundingBox3D",
            (view_type,) + ("System.Double",) * 6,
            managed_view,
            Double(min_x),
            Double(min_y),
            Double(min_z),
            Double(max_x),
            Double(max_y),
            Double(max_z),
        ))

    @staticmethod
    def radius_2d(
        view: CoordinateView | CoordinateIndexedView,
        center_x: float,
        center_y: float,
        radius: float,
    ) -> list[int]:
        view_type, managed_view = _managed_view(view)
        return _python_ints(_invoke_static(
            "CoordinateOps5",
            "FilterByRadius2D",
            (view_type,) + ("System.Double",) * 3,
            managed_view,
            Double(center_x),
            Double(center_y),
            Double(radius),
        ))

    @staticmethod
    def radius_3d(
        view: CoordinateView | CoordinateIndexedView,
        center_x: float,
        center_y: float,
        center_z: float,
        radius: float,
    ) -> list[int]:
        view_type, managed_view = _managed_view(view)
        return _python_ints(_invoke_static(
            "CoordinateOps5",
            "FilterByRadius3D",
            (view_type,) + ("System.Double",) * 4,
            managed_view,
            Double(center_x),
            Double(center_y),
            Double(center_z),
            Double(radius),
        ))


__all__ = [
    "CoordinateBuffer",
    "CoordinateIndexedView",
    "CoordinateOps",
    "CoordinateOps2",
    "CoordinateOps3",
    "CoordinateOps4",
    "CoordinateOps5",
    "CoordinatePointView",
    "CoordinateView",
]