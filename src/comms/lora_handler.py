"""
LoRa handler for the Agricultural Vision Edge Node.

Supports common serial LoRa modules (RAK, SX1262, SX127x, etc.)
that accept AT commands or a simple binary protocol over UART.
"""

from __future__ import annotations

import json
import threading
import time
from typing import Callable, Optional

from loguru import logger

try:
    import serial
    SERIAL_AVAILABLE = True
except ImportError:
    SERIAL_AVAILABLE = False
    logger.warning("pyserial not installed – LoRa disabled")


class LoRaHandler:
    """
    Simple LoRa transmitter/receiver over serial.

    This implementation assumes a module that accepts AT commands
    (e.g. RAK3172, RAK4631, or many SX1262 breakout boards with
    AT firmware). Adjust the AT command set for your specific module.
    """

    def __init__(self, config: dict):
        self.config = config.get("lora", {})
        self.enabled = self.config.get("enabled", False) and SERIAL_AVAILABLE
        self._ser: Optional[serial.Serial] = None
        self._thread: Optional[threading.Thread] = None
        self._running = False
        self._rx_callback: Optional[Callable[[str], None]] = None
        self._last_send = 0.0

    def start(self) -> None:
        if not self.enabled:
            logger.info("LoRa disabled")
            return

        port = self.config.get("port", "/dev/ttyUSB1")
        baud = self.config.get("baudrate", 9600)

        try:
            self._ser = serial.Serial(
                port=port,
                baudrate=baud,
                timeout=1.0,
                write_timeout=1.0,
            )
            time.sleep(0.5)
            self._configure_module()
            self._running = True
            self._thread = threading.Thread(
                target=self._rx_loop, daemon=True, name="LoRaRX"
            )
            self._thread.start()
            logger.info(f"LoRa started on {port} @ {baud}")
        except Exception as e:
            logger.error(f"Failed to open LoRa port {port}: {e}")
            self.enabled = False

    def _configure_module(self) -> None:
        """Send basic AT configuration (adapt to your module)."""
        if self._ser is None:
            return
        # Example AT commands – change according to your LoRa module datasheet
        commands = [
            "AT",
            f"AT+BAND={int(self.config.get('frequency', 868.1) * 1_000_000)}",
            f"AT+SF={self.config.get('spreading_factor', 7)}",
            "AT+MODE=0",  # 0 = transceiver mode on many modules
        ]
        for cmd in commands:
            self._send_raw(cmd)
            time.sleep(0.2)

    def _send_raw(self, data: str) -> None:
        if self._ser is None or not self._ser.is_open:
            return
        try:
            self._ser.write((data + "\r\n").encode("utf-8"))
        except Exception as e:
            logger.warning(f"LoRa write error: {e}")

    def send_detection_summary(self, node_id: str, result) -> None:
        """
        Send a compact JSON summary of detections.
        Keeps payload small for LoRa.
        """
        if not self.enabled:
            return

        interval = self.config.get("send_interval_sec", 30)
        now = time.time()
        if now - self._last_send < interval:
            return

        payload = {
            "id": node_id,
            "ts": int(now),
            "cnt": result.count,
            "dis": 1 if result.has_label("disease") else 0,
            "pst": result.count_by_label("pest"),
            "wed": 1 if result.has_label("weed") else 0,
            "frt": result.count_by_label("fruit"),
            "liv": result.count_by_label("livestock"),
        }

        msg = json.dumps(payload, separators=(",", ":"))
        max_len = self.config.get("max_payload", 64)
        if len(msg) > max_len:
            msg = msg[:max_len]

        # Example: many modules use AT+SEND=<len>,<data> or similar
        # Adjust to your module's command set
        at_cmd = f"AT+SEND=0,{len(msg)},{msg}"
        self._send_raw(at_cmd)
        self._last_send = now
        logger.debug(f"LoRa TX: {msg}")

    def set_rx_callback(self, callback: Callable[[str], None]) -> None:
        self._rx_callback = callback

    def _rx_loop(self) -> None:
        while self._running and self._ser and self._ser.is_open:
            try:
                line = self._ser.readline().decode("utf-8", errors="ignore").strip()
                if line and self._rx_callback:
                    self._rx_callback(line)
            except Exception as e:
                logger.warning(f"LoRa RX error: {e}")
                time.sleep(0.5)

    def stop(self) -> None:
        self._running = False
        if self._ser and self._ser.is_open:
            self._ser.close()
        logger.info("LoRa handler stopped")