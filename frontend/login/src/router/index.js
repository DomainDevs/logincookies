// Archivo: router/index.js
import { createRouter, createWebHistory } from "vue-router";
import HomeView from "../views/HomeView.vue";
import Login from "../views/Login.vue";
import Dashboard from "../components/Dashboard.vue";
import { authService } from "../services/authService";

const routes = [
  { path: "/", name: "home", component: HomeView },
  { path: "/login", name: "login", component: Login },
  { path: "/dashboard", name: "dashboard", component: Dashboard, meta: { requiresAuth: true } },
];

const router = createRouter({
  history: createWebHistory(import.meta.env.BASE_URL),
  routes,
});

router.beforeEach(async (to, from, next) => {
  console.log(`[router] Navegando a ${to.fullPath}`);

  // Si intenta ir al login y ya está autenticado
  if (to.name === "login" && authService.state.isAuthenticated) {
    console.log("🟢 [router] Usuario ya autenticado → redirigiendo a /dashboard");
    return next("/dashboard");
  }

  // Rutas protegidas
  if (to.meta.requiresAuth) {
    if (authService.state.isAuthenticated) {
      console.log("✅ [router] Acceso permitido a ruta protegida");
      return next();
    }

    console.log("⚠️ [router] Ruta protegida, intentando validar sesión vía cookie...");
    try {
      await authService.checkStatus(); // llama al método centralizado
      if (authService.state.isAuthenticated) {
        console.log("✅ [router] Sesión válida → acceso permitido");
        return next();
      }
    } catch (err) {
      console.warn("⚠️ [router] Error verificando sesión:", err);
    }

    console.warn("⛔ [router] Acceso denegado → redirigiendo a /login");
    return next("/login");
  }

  // Rutas públicas
  next();
});

export default router;
