"""
Hailo-based object detector for agricultural vision tasks.

This module is designed to work with a compiled .hef model
(e.g. YOLOv8n/s trained on disease / pest / weed / fruit / livestock).

On a real Raspberry Pi 5 + Hailo setup you would use the official
HailoRT Python API. Here we provide a clean interface and a
fallback mock for development on non-Hailo machines.
"""

from __future__ import annotations

import time
from dataclasses import dataclass, field
from pathlib import Path
from typing import List, Optional, Tuple

import numpy as np
from loguru import logger

# ---------------------------------------------------------------------------
# Try to import real HailoRT. If not available we fall back to a mock.
# ---------------------------------------------------------------------------
try:
    from hailo_platform import (
        HEF,
        VDevice,
        HailoStreamInterface,
        InferVStreams,
        ConfigureParams,
        InputVStreamParams,
        OutputVStreamParams,
        FormatType,
    )

    HAILO_AVAILABLE = True
except ImportError:
    HAILO_AVAILABLE = False
    logger.warning(
        "HailoRT not found – running in MOCK mode. "
        "Install HailoRT on the Raspberry Pi for real inference."
    )


@dataclass
class Detection:
    """Single detection result."""
    label: str
    confidence: float
    bbox: Tuple[float, float, float, float]  # x1, y1, x2, y2 (normalized 0-1)
    class_id: int


@dataclass
class DetectionResult:
    """Result of one inference cycle."""
    detections: List[Detection] = field(default_factory=list)
    inference_ms: float = 0.0
    timestamp: float = field(default_factory=time.time)

    @property
    def count(self) -> int:
        return len(self.detections)

    def count_by_label(self, label: str) -> int:
        return sum(1 for d in self.detections if d.label == label)

    def has_label(self, label: str) -> bool:
        return any(d.label == label for d in self.detections)


class HailoDetector:
    """
    High-level detector interface.

    Usage:
        detector = HailoDetector(model_path, labels_path, input_size=(640, 640))
        result = detector.predict(frame_bgr)
    """

    def __init__(
        self,
        model_path: str,
        labels_path: str,
        input_size: Tuple[int, int] = (640, 640),
        confidence_threshold: float = 0.45,
        nms_threshold: float = 0.5,
    ):
        self.model_path = Path(model_path)
        self.labels_path = Path(labels_path)
        self.input_size = input_size
        self.confidence_threshold = confidence_threshold
        self.nms_threshold = nms_threshold

        self.labels = self._load_labels()
        self._hef = None
        self._network_group = None
        self._input_vstream_info = None
        self._output_vstream_info = None
        self._mock_mode = not HAILO_AVAILABLE

        if not self._mock_mode:
            self._init_hailo()
        else:
            logger.info("HailoDetector running in MOCK mode")

    def _load_labels(self) -> List[str]:
        if not self.labels_path.exists():
            logger.warning(f"Labels file not found: {self.labels_path}")
            return ["object"]
        with open(self.labels_path, "r", encoding="utf-8") as f:
            labels = [line.strip() for line in f if line.strip()]
        logger.info(f"Loaded {len(labels)} labels")
        return labels

    def _init_hailo(self):
        """Initialize Hailo device and network (real hardware)."""
        logger.info(f"Loading HEF model: {self.model_path}")
        self._hef = HEF(str(self.model_path))

        # This is a simplified initialization.
        # In production you should follow the official HailoRT examples
        # for your specific model architecture (YOLO post-processing etc.).
        params = ConfigureParams.create_from_hef(
            hef=self._hef, interface=HailoStreamInterface.PCIe
        )
        target = VDevice()
        self._network_group = target.configure(self._hef, params)[0]
        self._network_group_params = self._network_group.create_params()

        self._input_vstream_info = self._hef.get_input_vstream_infos()
        self._output_vstream_info = self._hef.get_output_vstream_infos()

        logger.info("Hailo network configured successfully")

    def preprocess(self, frame: np.ndarray) -> np.ndarray:
        """Resize and prepare frame for the model."""
        import cv2

        h, w = self.input_size
        resized = cv2.resize(frame, (w, h))
        # Most Hailo YOLO models expect RGB
        rgb = cv2.cvtColor(resized, cv2.COLOR_BGR2RGB)
        return rgb

    def predict(self, frame: np.ndarray) -> DetectionResult:
        """
        Run inference on a BGR frame.

        Returns a DetectionResult with list of detections.
        """
        start = time.perf_counter()

        if self._mock_mode:
            result = self._mock_predict(frame)
        else:
            result = self._real_predict(frame)

        result.inference_ms = (time.perf_counter() - start) * 1000.0
        return result

    def _real_predict(self, frame: np.ndarray) -> DetectionResult:
        """Real Hailo inference path (to be completed with your model)."""
        # Placeholder – replace with actual HailoRT inference + post-processing
        # according to the official YOLO examples for Hailo.
        logger.debug("Running real Hailo inference (placeholder)")
        # For now fall back to mock so the rest of the system can be tested
        return self._mock_predict(frame)

    def _mock_predict(self, frame: np.ndarray) -> DetectionResult:
        """
        Mock detections for development without Hailo hardware.
        Generates a few fake detections so the rest of the pipeline can be tested.
        """
        h, w = frame.shape[:2]
        detections = []

        # Simulate occasional detections
        import random
        if random.random() > 0.4:
            label = random.choice(self.labels)
            conf = random.uniform(0.5, 0.95)
            x1 = random.uniform(0.1, 0.5)
            y1 = random.uniform(0.1, 0.5)
            x2 = x1 + random.uniform(0.1, 0.3)
            y2 = y1 + random.uniform(0.1, 0.3)
            detections.append(
                Detection(
                    label=label,
                    confidence=conf,
                    bbox=(x1, y1, min(x2, 0.95), min(y2, 0.95)),
                    class_id=self.labels.index(label) if label in self.labels else 0,
                )
            )

        return DetectionResult(detections=detections)

    def draw_detections(self, frame: np.ndarray, result: DetectionResult) -> np.ndarray:
        """Draw bounding boxes and labels on the frame (BGR)."""
        import cv2

        output = frame.copy()
        h, w = output.shape[:2]

        for det in result.detections:
            x1 = int(det.bbox[0] * w)
            y1 = int(det.bbox[1] * h)
            x2 = int(det.bbox[2] * w)
            y2 = int(det.bbox[3] * h)

            color = (0, 255, 0)
            if det.label in ("disease", "pest", "weed"):
                color = (0, 0, 255)

            cv2.rectangle(output, (x1, y1), (x2, y2), color, 2)
            text = f"{det.label} {det.confidence:.2f}"
            cv2.putText(
                output, text, (x1, max(y1 - 8, 12)),
                cv2.FONT_HERSHEY_SIMPLEX, 0.5, color, 1, cv2.LINE_AA
            )
        return output