<script setup>
import { ref, onMounted } from "vue";
import { authService } from "@/services/authService";

const datos = ref([]);

onMounted(async () => {
  try {
    console.log("📡 [ListaDatos] Solicitando /auth/datos…");
    const response = await authService.api.get("/auth/datos", { withCredentials: true });
    datos.value = response.data;
    console.log("✅ [ListaDatos] Datos recibidos:", datos.value);
  } catch (error) {
    console.error("❌ [ListaDatos] Error cargando datos:", error);
  }
});
</script>

<template>
  <div class="p-4 bg-gray-100 rounded-lg shadow-md">
    <h2 class="text-lg font-bold mb-2">Lista de Datos</h2>
    <ul>
      <li v-for="item in datos" :key="item.id" class="p-2 border-b border-gray-300">
        {{ item.id }} - {{ item.nombre }}
      </li>
    </ul>
  </div>
</template>
