"""
Modbus RTU handler for the Agricultural Vision Edge Node.

Acts as a Modbus slave so the edge automation controller can
read detection results and status registers.
"""

from __future__ import annotations

import threading
import time
from typing import Dict, Optional

from loguru import logger

try:
    from pymodbus.server import StartSerialServer
    from pymodbus.datastore import (
        ModbusSlaveContext,
        ModbusServerContext,
        ModbusSequentialDataBlock,
    )
    from pymodbus.device import DeviceInformationFactory, ModbusDeviceIdentification
    PYMODBUS_AVAILABLE = True
except ImportError:
    PYMODBUS_AVAILABLE = False
    logger.warning("pymodbus not installed – Modbus disabled")


class ModbusHandler:
    """
    Simple Modbus RTU slave.

    Register map (holding registers, 0-based):
        0  : total detections in last cycle
        1  : disease flag (0/1)
        2  : pest count
        3  : weed flag (0/1)
        4  : fruit count
        5  : livestock count
        10 : status (0=idle, 1=running, 2=error)
        11 : heartbeat counter
    """

    def __init__(self, config: dict):
        self.config = config.get("modbus", {})
        self.enabled = self.config.get("enabled", False) and PYMODBUS_AVAILABLE
        self._context: Optional[ModbusServerContext] = None
        self._thread: Optional[threading.Thread] = None
        self._running = False
        self._heartbeat = 0

        # Local mirror of the registers we care about
        self._values: Dict[str, int] = {
            "detection_count": 0,
            "disease_flag": 0,
            "pest_count": 0,
            "weed_flag": 0,
            "fruit_count": 0,
            "livestock_count": 0,
            "status": 0,
            "heartbeat": 0,
        }

        self._reg_map = self.config.get("registers", {})

    def start(self) -> None:
        if not self.enabled:
            logger.info("Modbus RTU disabled")
            return

        # Create a simple data block with enough registers
        store = ModbusSlaveContext(
            hr=ModbusSequentialDataBlock(0, [0] * 100)
        )
        self._context = ModbusServerContext(slaves=store, single=True)

        identity = ModbusDeviceIdentification()
        identity.VendorName = "AgriVision"
        identity.ProductCode = "EDGE-NODE"
        identity.VendorUrl = "https://example.com"
        identity.ProductName = "Agricultural Vision Edge Node"
        identity.ModelName = "RPi5-Hailo"
        identity.MajorMinorRevision = "1.0"

        self._running = True
        self._thread = threading.Thread(
            target=self._run_server,
            args=(identity,),
            daemon=True,
            name="ModbusRTU",
        )
        self._thread.start()
        logger.info(
            f"Modbus RTU slave started on {self.config.get('port')} "
            f"(slave_id={self.config.get('slave_id', 1)})"
        )

    def _run_server(self, identity):
        try:
            StartSerialServer(
                context=self._context,
                identity=identity,
                port=self.config.get("port", "/dev/ttyUSB0"),
                baudrate=self.config.get("baudrate", 9600),
                parity=self.config.get("parity", "N"),
                stopbits=self.config.get("stopbits", 1),
                bytesize=self.config.get("bytesize", 8),
                timeout=self.config.get("timeout", 1.0),
            )
        except Exception as e:
            logger.error(f"Modbus server error: {e}")
            self._running = False

    def update_from_detections(self, result) -> None:
        """Update registers from a DetectionResult object."""
        if not self.enabled or self._context is None:
            return

        self._values["detection_count"] = result.count
        self._values["disease_flag"] = 1 if result.has_label("disease") else 0
        self._values["pest_count"] = result.count_by_label("pest")
        self._values["weed_flag"] = 1 if result.has_label("weed") else 0
        self._values["fruit_count"] = result.count_by_label("fruit")
        self._values["livestock_count"] = result.count_by_label("livestock")
        self._values["status"] = 1  # running

        self._write_registers()

    def set_status(self, status: int) -> None:
        self._values["status"] = status
        self._write_registers()

    def heartbeat(self) -> None:
        self._heartbeat = (self._heartbeat + 1) % 65535
        self._values["heartbeat"] = self._heartbeat
        self._write_registers()

    def _write_registers(self) -> None:
        if self._context is None:
            return
        try:
            slave = self._context[0]  # single slave
            for name, value in self._values.items():
                addr = self._reg_map.get(name)
                if addr is not None:
                    slave.setValues(3, addr, [int(value)])  # 3 = holding registers
        except Exception as e:
            logger.warning(f"Failed to update Modbus registers: {e}")

    def stop(self) -> None:
        self._running = False
        # StartSerialServer is blocking; in a real implementation you would
        # use a more controllable server loop. For this skeleton we rely on
        # daemon thread termination.
        logger.info("Modbus handler stopped")