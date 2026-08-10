# Agricultural Vision Edge Node

Python application for **Raspberry Pi 5 + Hailo** that performs agricultural computer vision and reports results via **Modbus RTU** and **LoRa**.

## Supported Tasks

- Crop disease detection
- Pest detection & counting
- Weed detection
- Fruit detection & yield estimation support
- Livestock monitoring

## Hardware Target

- Raspberry Pi 5 (8 GB recommended) or Compute Module 5
- Hailo-8 / Hailo-8L AI accelerator (AI HAT+ or M.2)
- Camera (Picamera2 / CSI or USB)
- RS-485 / USB-RS485 adapter for Modbus RTU
- LoRa module (RAK, SX1262, SX127x, etc.) connected via UART

## Project Structure

```text
agri_vision_edge/
├── config/
│   └── config.yaml          # Main configuration
├── models/
│   ├── labels.txt           # Class labels
│   └── yolov8n_agri.hef     # Place your compiled Hailo model here
├── src/
│   ├── core/
│   │   ├── app.py           # Main application
│   │   └── config_loader.py
│   ├── vision/
│   │   ├── camera.py
│   │   └── hailo_detector.py
│   └── comms/
│       ├── modbus_handler.py
│       └── lora_handler.py
├── logs/
├── scripts/
│   └── run.sh
├── main.py
├── requirements.txt
└── README.md
```

## Quick Start

### 1. Install system dependencies (Raspberry Pi OS)

```bash
sudo apt update
sudo apt install -y python3-pip python3-venv python3-opencv libcamera-dev
```

### 2. Create virtual environment

```bash
cd agri_vision_edge
python3 -m venv venv
source venv/bin/activate
pip install -r requirements.txt
```

### 3. Install HailoRT

Follow the official Hailo documentation for Raspberry Pi 5 / AI HAT+ installation.  
After installation the `hailo_platform` Python package should be available.

### 4. Prepare the model

- Train or download a YOLO model (YOLOv8n/s recommended)
- Convert it to Hailo Executable Format (`.hef`) using the Hailo Dataflow Compiler
- Place the `.hef` file in `models/` and update `config/config.yaml`

### 5. Configure

Edit `config/config.yaml`:

- Camera source and resolution
- Modbus serial port, baudrate, slave ID and register map
- LoRa serial port and radio parameters
- Detection interval, confidence thresholds, etc.

### 6. Run

```bash
source venv/bin/activate
python main.py

# or
chmod +x scripts/run.sh
./scripts/run.sh
```

## Modbus RTU Register Map (example)

| Address | Name             | Description                        |
|---------|------------------|------------------------------------|
| 0       | detection_count  | Total detections in last cycle     |
| 1       | disease_flag     | 1 if disease detected              |
| 2       | pest_count       | Number of pests detected           |
| 3       | weed_flag        | 1 if weed detected                 |
| 4       | fruit_count      | Number of fruits detected          |
| 5       | livestock_count  | Number of animals detected         |
| 10      | status           | 0=idle, 1=running, 2=error         |
| 11      | heartbeat        | Incrementing counter               |

The edge automation controller can poll these holding registers.

## LoRa Payload

A compact JSON summary is sent periodically, for example:

```json
{"id":"agri-node-001","ts":1723200000,"cnt":3,"dis":1,"pst":2,"wed":0,"frt":0,"liv":0}
```

## Development Notes

- The Hailo detector falls back to a **mock mode** when HailoRT is not installed. This allows you to develop and test Modbus + LoRa logic on a normal PC.
- Replace the placeholder inference code in `hailo_detector.py` with the official Hailo YOLO post-processing pipeline for your specific model.
- Adjust the AT commands in `lora_handler.py` according to the exact LoRa module you use.

## License

MIT (or your preferred license)
