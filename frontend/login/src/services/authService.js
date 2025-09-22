// authService.js
import axios from "axios";
import { reactive } from "vue";

const API_URL = "https://localhost:7047/api";
let refreshInFlight = null; // evita carreras de refresh simultáneas

class AuthService {
  constructor() {
    this.state = reactive({
      isAuthenticated: false,
      checkingSession: false
    });

    this.api = axios.create({
      baseURL: API_URL,
      withCredentials: true // necesario para cookies HttpOnly
    });

    // Interceptor para manejar 401 y refresh automático
    this.api.interceptors.response.use(
      res => res,
      async (error) => {
        const original = error.config;
        if (error.response?.status === 401 && !original._retry) {
          console.warn("⚠️ [authService] 401 recibido, intentando refresh…");
          original._retry = true;
          const refreshed = await this.tryRefreshToken();
          if (refreshed) {
            console.log("✅ [authService] Reintentando request después de refresh");
            return this.api(original);
          }
          console.error("⛔ [authService] Refresh inválido → logout");
          await this.logout();
        }
        return Promise.reject(error);
      }
    );

    this.init();
  }

  // Inicialización
  async init() {
    await this.checkStatus();
    this.startTokenChecker();
  }

  // Verifica estado de sesión
  async checkStatus() {
    try {
      console.log("🔎 [authService] Consultando estado de sesión...");
      const { data } = await this.api.get("/auth/status");
      this.state.isAuthenticated = data.authenticated;
      console.log(`🟢 [authService] Auth status: ${data.authenticated ? "✅ autenticado" : "⛔ no autenticado"}`);
    } catch (err) {
      console.warn("⚠️ [authService] Error consultando estado de sesión:", err);
      this.state.isAuthenticated = false;
    }
  }

  // Login
  async login(username, password) {
    console.log("[authService] Iniciando login…");
    try {
      await this.api.post("/auth/login", { username, password });
      console.log("✅ [authService] Login OK");
      await this.checkStatus(); // actualiza estado desde cookie HttpOnly
      return true;
    } catch (err) {
      console.error("❌ [authService] Error en login:", err);
      this.state.isAuthenticated = false;
      return false;
    }
  }

  // Refresh de access token usando cookies HttpOnly
async tryRefreshToken() {
  if (refreshInFlight) return refreshInFlight;

  refreshInFlight = (async () => {
    console.log("🔄 [authService] Renovando accessToken vía cookie...");
    try {
      const { data } = await this.api.post("/auth/refresh");
      console.log("✅ [authService] AccessToken renovado");

      // Solo actualizamos isAuthenticated si el backend lo confirma
      if (data.authenticated !== undefined) {
        this.state.isAuthenticated = data.authenticated;
      }

      refreshInFlight = null;
      return true;
    } catch (err) {
      console.error("❌ [authService] Refresh inválido o expirado:", err);
      this.state.isAuthenticated = false;
      refreshInFlight = null;
      return false;
    }
  })();

  return refreshInFlight;
}


  // Logout
  async logout() {
    console.log("🚪 [authService] Cerrando sesión…");
    try {
      await this.api.post("/auth/logout");
    } catch (err) {
      console.warn("⚠️ [authService] Error cerrando sesión en servidor:", err);
    }
    this.state.isAuthenticated = false;
    console.log("👋 [authService] Sesión cerrada → /login");
    if (typeof window !== "undefined") window.location.href = "/login";
  }

  // Token checker periódico
  startTokenChecker() {
    const intervalMs = 90000; // cada 45, por ejemplo
    setInterval(async () => {
      if (!this.state.isAuthenticated) return;
      try {
        await this.tryRefreshToken();
      } catch {}
    }, intervalMs);
  }
}

export const authService = new AuthService();
export default authService;
