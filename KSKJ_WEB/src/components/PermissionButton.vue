<template>
  <el-button
    v-if="hasPermission"
    v-bind="$attrs"
    @click="$emit('click', $event)"
  >
    <slot />
  </el-button>
</template>

<script setup lang="ts">
import { computed } from 'vue'
import { useAuthStore } from '@/stores/auth'

interface Props {
  permission?: string
  role?: string | string[]
}

const props = defineProps<Props>()
const authStore = useAuthStore()

// 检查权限
const hasPermission = computed(() => {
  // 如果指定了权限，检查权限
  if (props.permission) {
    return authStore.hasPermission(props.permission)
  }
  
  // 如果指定了角色，检查角色
  if (props.role) {
    return authStore.hasRole(props.role)
  }
  
  // 默认显示
  return true
})

defineEmits<{
  click: [event: Event]
}>()
</script> 