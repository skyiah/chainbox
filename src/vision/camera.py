"""
Camera abstraction for Raspberry Pi (Picamera2) and USB cameras.
"""

from __future__ import annotations

from typing import Optional, Tuple

import numpy as np
from loguru import logger


class Camera:
    """Unified camera interface."""

    def __init__(
        self,
        source: str = "picamera",
        device_id: int = 0,
        resolution: Tuple[int, int] = (640, 640),
        rotation: int = 0,
    ):
        self.source = source.lower()
        self.device_id = device_id
        self.resolution = resolution
        self.rotation = rotation
        self._cam = None
        self._is_open = False

    def open(self) -> None:
        if self._is_open:
            return

        if self.source == "picamera":
            self._open_picamera()
        else:
            self._open_opencv()

        self._is_open = True
        logger.info(f"Camera opened ({self.source}) @ {self.resolution}")

    def _open_picamera(self):
        try:
            from picamera2 import Picamera2

            self._cam = Picamera2()
            config = self._cam.create_preview_configuration(
                main={"size": self.resolution, "format": "RGB888"}
            )
            self._cam.configure(config)
            self._cam.start()
        except Exception as e:
            logger.error(f"Failed to open Picamera2: {e}")
            logger.info("Falling back to OpenCV VideoCapture")
            self.source = "usb"
            self._open_opencv()

    def _open_opencv(self):
        import cv2

        self._cam = cv2.VideoCapture(self.device_id)
        if not self._cam.isOpened():
            raise RuntimeError(f"Cannot open camera device {self.device_id}")
        self._cam.set(cv2.CAP_PROP_FRAME_WIDTH, self.resolution[0])
        self._cam.set(cv2.CAP_PROP_FRAME_HEIGHT, self.resolution[1])

    def read(self) -> Optional[np.ndarray]:
        """Return a BGR frame or None on failure."""
        if not self._is_open:
            self.open()

        if self.source == "picamera":
            frame = self._cam.capture_array()
            # Picamera2 returns RGB
            import cv2
            frame = cv2.cvtColor(frame, cv2.COLOR_RGB2BGR)
        else:
            ret, frame = self._cam.read()
            if not ret:
                return None

        if self.rotation:
            import cv2
            rot_code = {
                90: cv2.ROTATE_90_CLOCKWISE,
                180: cv2.ROTATE_180,
                270: cv2.ROTATE_90_COUNTERCLOCKWISE,
            }.get(self.rotation)
            if rot_code is not None:
                frame = cv2.rotate(frame, rot_code)

        return frame

    def release(self) -> None:
        if not self._is_open:
            return
        if self.source == "picamera" and self._cam is not None:
            self._cam.stop()
            self._cam.close()
        elif self._cam is not None:
            self._cam.release()
        self._is_open = False
        logger.info("Camera released")

    def __enter__(self):
        self.open()
        return self

    def __exit__(self, exc_type, exc_val, exc_tb):
        self.release()