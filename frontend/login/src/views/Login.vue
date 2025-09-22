<!--Archivo: Login.vue-->
<template>
  <div class="login-container">
    <h2>Login</h2>
    <form @submit.prevent="login">
      <input type="text" v-model="username" placeholder="Username" required />
      <input type="password" v-model="password" placeholder="Password" required />
      <button type="submit">Login</button>
    </form>
    <p v-if="errorMessage" class="error">{{ errorMessage }}</p>
  </div>
</template>

<script setup>
import { ref, watch, toRefs, onMounted } from "vue";
import { useRouter } from "vue-router";
import { authService } from "@/services/authService";

const router = useRouter();
const username = ref("");
const password = ref("");
const errorMessage = ref("");

// Reactividad
const { isAuthenticated } = toRefs(authService.state);

// Redirige automáticamente si ya está autenticado
watch(isAuthenticated, (auth) => {
  if (auth) {
    console.log("🟢 [Login] Usuario autenticado → SPA redirigiendo a /dashboard");
    router.replace("/dashboard"); // navegación SPA
  }
});

onMounted(() => {
  if (authService.state.isAuthenticated) {
    console.log("🟢 [Login] Al montar, usuario ya autenticado → SPA redirigiendo");
    router.replace("/dashboard");
  }
});

const login = async () => {
  try {
    console.log("📡 [Login] Intentando login con:", username.value);
    const ok = await authService.login(username.value, password.value); // backend maneja HttpOnly cookie
    if (ok) {
      console.log("✅ [Login] Login exitoso → SPA redirigiendo a /dashboard");
      router.replace("/dashboard");
    } else {
      errorMessage.value = "Credenciales inválidas";
    }
  } catch (err) {
    console.error("❌ [Login] Error en login:", err);
    errorMessage.value = err?.response?.data || "Login failed";
  }
};
</script>

<style scoped>
.login-container {
  max-width: 400px;
  margin: 50px auto;
  padding: 20px;
  border: 1px solid #ccc;
  border-radius: 8px;
}
input {
  display: block;
  width: 100%;
  margin: 10px 0;
  padding: 8px;
}
button {
  width: 100%;
  padding: 10px;
  background: #42b983;
  border: none;
  color: white;
  font-size: 16px;
  cursor: pointer;
}
.error {
  color: red;
  margin-top: 10px;
}
</style>
