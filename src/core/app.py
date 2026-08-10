"""
Main application for the Agricultural Vision Edge Node.
"""

from __future__ import annotations

import signal
import sys
import time
from pathlib import Path

from loguru import logger

# Local imports
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

from core.config_loader import load_config
from vision.camera import Camera
from vision.hailo_detector import HailoDetector
from comms.modbus_handler import ModbusHandler
from comms.lora_handler import LoRaHandler


class AgriVisionApp:
    def __init__(self, config_path: str = "config/config.yaml"):
        self.config = load_config(config_path)
        self.running = False

        # Components
        self.camera = None
        self.detector = None
        self.modbus = None
        self.lora = None

        self._setup_logging()
        self._init_components()

    def _setup_logging(self):
        log_level = self.config.get("app", {}).get("log_level", "INFO")
        log_file = self.config.get("app", {}).get("log_file", "logs/agri_vision.log")

        Path(log_file).parent.mkdir(parents=True, exist_ok=True)

        logger.remove()
        logger.add(
            sys.stderr,
            level=log_level,
            format="<green>{time:YYYY-MM-DD HH:mm:ss}</green> | "
                   "<level>{level: <8}</level> | "
                   "<cyan>{name}</cyan>:<cyan>{function}</cyan> - "
                   "<level>{message}</level>",
        )
        logger.add(
            log_file,
            level=log_level,
            rotation="10 MB",
            retention="7 days",
            format="{time:YYYY-MM-DD HH:mm:ss} | {level: <8} | {name}:{function} - {message}",
        )

    def _init_components(self):
        node_cfg = self.config.get("node", {})
        cam_cfg = self.config.get("camera", {})
        vis_cfg = self.config.get("vision", {})

        logger.info(f"Starting node: {node_cfg.get('id')} – {node_cfg.get('name')}")

        # Camera
        self.camera = Camera(
            source=cam_cfg.get("source", "picamera"),
            device_id=cam_cfg.get("device_id", 0),
            resolution=tuple(cam_cfg.get("resolution", [640, 640])),
            rotation=cam_cfg.get("rotation", 0),
        )

        # Detector
        self.detector = HailoDetector(
            model_path=vis_cfg.get("model_path", "models/yolov8n_agri.hef"),
            labels_path=vis_cfg.get("labels_path", "models/labels.txt"),
            input_size=tuple(vis_cfg.get("input_size", [640, 640])),
            confidence_threshold=vis_cfg.get("confidence_threshold", 0.45),
            nms_threshold=vis_cfg.get("nms_threshold", 0.5),
        )

        # Communications
        self.modbus = ModbusHandler(self.config)
        self.lora = LoRaHandler(self.config)

    def start(self):
        logger.info("Initializing hardware...")
        self.camera.open()
        self.modbus.start()
        self.lora.start()

        self.running = True
        self.modbus.set_status(1)  # running

        # Graceful shutdown
        signal.signal(signal.SIGINT, self._signal_handler)
        signal.signal(signal.SIGTERM, self._signal_handler)

        logger.info("Agricultural Vision Edge Node is running")
        self._main_loop()

    def _main_loop(self):
        app_cfg = self.config.get("app", {})
        interval = app_cfg.get("detection_interval_sec", 2.0)
        heartbeat_interval = app_cfg.get("heartbeat_interval_sec", 10)
        save_detections = app_cfg.get("save_detections", False)
        save_path = Path(app_cfg.get("save_path", "logs/detections"))
        if save_detections:
            save_path.mkdir(parents=True, exist_ok=True)

        node_id = self.config.get("node", {}).get("id", "unknown")
        last_heartbeat = 0.0

        while self.running:
            loop_start = time.time()

            # 1. Capture frame
            frame = self.camera.read()
            if frame is None:
                logger.warning("Failed to read frame")
                time.sleep(0.5)
                continue

            # 2. Run detection
            result = self.detector.predict(frame)

            if result.count > 0:
                logger.info(
                    f"Detections: {result.count} | "
                    f"disease={result.has_label('disease')} "
                    f"pest={result.count_by_label('pest')} "
                    f"weed={result.has_label('weed')} "
                    f"fruit={result.count_by_label('fruit')} "
                    f"livestock={result.count_by_label('livestock')} "
                    f"({result.inference_ms:.1f} ms)"
                )

            # 3. Update Modbus registers
            self.modbus.update_from_detections(result)

            # 4. Send LoRa summary (rate-limited inside handler)
            self.lora.send_detection_summary(node_id, result)

            # 5. Optional: save annotated image
            if save_detections and result.count > 0:
                annotated = self.detector.draw_detections(frame, result)
                import cv2
                filename = save_path / f"det_{int(time.time())}.jpg"
                cv2.imwrite(str(filename), annotated)

            # 6. Heartbeat
            now = time.time()
            if now - last_heartbeat >= heartbeat_interval:
                self.modbus.heartbeat()
                last_heartbeat = now

            # Maintain interval
            elapsed = time.time() - loop_start
            sleep_time = max(0.0, interval - elapsed)
            time.sleep(sleep_time)

    def _signal_handler(self, sig, frame):
        logger.info(f"Received signal {sig}, shutting down...")
        self.stop()

    def stop(self):
        self.running = False
        self.modbus.set_status(0)
        self.modbus.stop()
        self.lora.stop()
        if self.camera:
            self.camera.release()
        logger.info("Node stopped cleanly")


def main():
    import argparse

    parser = argparse.ArgumentParser(description="Agricultural Vision Edge Node")
    parser.add_argument(
        "-c", "--config",
        default="config/config.yaml",
        help="Path to configuration file",
    )
    args = parser.parse_args()

    app = AgriVisionApp(config_path=args.config)
    try:
        app.start()
    except Exception as e:
        logger.exception(f"Fatal error: {e}")
        app.stop()
        sys.exit(1)


if __name__ == "__main__":
    main()