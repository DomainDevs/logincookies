<!--Archivo: Dashboard.vue-->
<template>
  <div class="dashboard-container">
    <h2>¡Bienvenido a tu Dashboard!</h2>
    <ListaDatos />

    <p v-if="isAuthenticated">Has iniciado sesión con éxito.</p>
    <p v-else>Verificando sesión…</p>

    <p v-if="data">Datos del API: {{ data.message }}</p>
    <p v-else>Cargando datos...</p>

    <button @click="logout" class="logout-button">Cerrar Sesión</button>
  </div>
</template>

<script setup>
import { useRouter } from "vue-router";
import { ref, onMounted, watch, toRefs } from "vue";
import { authService } from "@/services/authService";

const router = useRouter();
const { isAuthenticated } = toRefs(authService.state);
const data = ref(null);

// Cargar datos protegidos usando solo HttpOnly cookie
const loadProtectedData = async () => {
  try {
    console.log("📡 [Dashboard] Solicitando datos protegidos…");
    const res = await authService.api.get("/auth/protected", { withCredentials: true });
    data.value = res.data;
    console.log("✅ [Dashboard] Datos recibidos:", data.value);
  } catch (err) {
    console.error("❌ [Dashboard] Error al cargar datos:", err);
    await authService.logout();
  }
};

// Logout SPA
const logout = async () => {
  console.log("🚪 [Dashboard] Cerrando sesión…");
  await authService.logout();
  // navegación SPA
  router.replace("/login");
};

// Reactividad: redirige SPA si el usuario deja de estar autenticado
watch(isAuthenticated, (auth) => {
  if (!auth && router.currentRoute.value.name !== "login") {
    console.log("⚠️ [Dashboard] Usuario no autenticado → SPA redirigiendo a /login");
    router.replace("/login");
  }
});

onMounted(async () => {
  console.log("⏳ [Dashboard] Montando componente…");

  // Intentar refresh automático usando HttpOnly cookie
  if (!authService.state.isAuthenticated) {
    console.log("⚠️ [Dashboard] No autenticado al montar → intentando refresh");
    const refreshed = await authService.tryRefreshToken();
    if (!refreshed) {
      console.warn("❌ [Dashboard] Refresh fallido → logout");
      await authService.logout();
      return;
    }
  }

  await loadProtectedData();
});

import ListaDatos from "./ListaDatos.vue";


</script>

<style scoped>
.dashboard-container {
  max-width: 600px;
  margin: 2rem auto;
  padding: 1.5rem;
  background: #9B2828FF;
  border-radius: 8px;
  text-align: center;
  box-shadow: 0 2px 6px rgba(0,0,0,0.1);
}
.logout-button {
  margin-top: 1rem;
  padding: 0.6rem 1.2rem;
  background: #e63946;
  color: white;
  border: none;
  border-radius: 6px;
  cursor: pointer;
}
.logout-button:hover {
  background: #d62828;
}
</style>
