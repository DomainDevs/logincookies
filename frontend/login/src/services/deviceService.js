// services/deviceService.js

class DeviceService {
  constructor() {
    this.key = "deviceId";   // clave para localStorage
    this.deviceId = null;     // cache interno
  }

  // Obtiene o genera el DeviceId
  getDeviceId() {
    if (!this.deviceId) {
      // Verifica si ya existe en localStorage
      this.deviceId = localStorage.getItem(this.key);

      // Si no existe, genera uno nuevo
      if (!this.deviceId) {
        this.deviceId = crypto.randomUUID(); // UUIDv4
        localStorage.setItem(this.key, this.deviceId);
        console.log("🆕 [DeviceService] Nuevo DeviceId generado:", this.deviceId);
      } else {
        console.log("🔄 [DeviceService] DeviceId existente:", this.deviceId);
      }
    }
    return this.deviceId;
  }
}

// Exporta un singleton, se ejecuta solo una vez
export const deviceService = new DeviceService();
