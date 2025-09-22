import { authService } from "./services/authService";
import { deviceService } from "@/services/deviceService";

// Usa el Axios centralizado del authService
export default authService.api;


const deviceId = deviceService.getDeviceId();