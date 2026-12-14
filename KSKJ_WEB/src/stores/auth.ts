import { defineStore } from 'pinia'
import { ref, computed } from 'vue'
import { authApi } from '@/api'
import { ElMessage } from 'element-plus'
import Cookies from 'js-cookie'

// nan_T 2026-12-14：宁波后端角色为数字（0-管理员 / 1-操作员 / 2-观察员）
const roleToString = (role?: number): 'admin' | 'operator' | 'viewer' => {
  if (role === 0) return 'admin'
  if (role === 1) return 'operator'
  return 'viewer'
}

export interface WcsUser {
  id?: number
  userName?: string
  role?: number
}

export const useAuthStore = defineStore('auth', () => {
  const user = ref<WcsUser | null>(null)
  const token = ref<string | null>(Cookies.get('token') || null)
  const permissions = ref<string[]>([])

  const isAuthenticated = computed(() => !!token.value && !!user.value)
  const userRole = computed(() => roleToString(user.value?.role))
  const userName = computed(() => user.value?.userName || '未知用户')

  const hasPermission = (permission: string) => {
    if (userRole.value === 'admin') return true
    return permissions.value.includes(permission)
  }

  const hasRole = (role: string | string[]) => {
    if (Array.isArray(role)) {
      return role.includes(userRole.value)
    }
    return userRole.value === role
  }

  const login = async (loginData: any) => {
    const response = await authApi.login(loginData)
    const userData = response.data?.user
    token.value = response.data?.token || 'cookie-session'
    user.value = userData || null

    const expires = new Date(Date.now() + (response.data?.expiresIn || 1800) * 1000)
    Cookies.set('token', token.value, { expires })
    Cookies.set('user', JSON.stringify(userData), { expires })
    localStorage.setItem('user', JSON.stringify(userData))

    setPermissionsByRole(roleToString(userData?.role))
    return response.data
  }

  const logout = async () => {
    try {
      await authApi.logout()
    } catch (error) {
      console.error('登出请求失败:', error)
    } finally {
      user.value = null
      token.value = null
      permissions.value = []
      Cookies.remove('token')
      Cookies.remove('user')
      localStorage.removeItem('user')
    }
  }

  const getCurrentUser = async () => {
    const response = await authApi.getCurrentUser()
    const data = response.data || {}
    user.value = {
      userName: data.userName,
      role: data.role !== undefined && data.role !== null ? Number(data.role) : undefined
    }
    if (!token.value) {
      token.value = 'cookie-session'
      Cookies.set('token', token.value)
    }
    setPermissionsByRole(roleToString(user.value.role))
    return user.value
  }

  const setPermissionsByRole = (role: 'admin' | 'operator' | 'viewer') => {
    switch (role) {
      case 'admin':
        permissions.value = ['task:read', 'task:write', 'fault:read', 'fault:resolve', 'system:config', 'user:manage']
        break
      case 'operator':
        permissions.value = ['task:read', 'task:write', 'fault:read', 'fault:resolve']
        break
      default:
        permissions.value = ['task:read', 'fault:read']
        break
    }
  }

  const initAuth = async () => {
    const cookieToken = Cookies.get('token')
    const savedUser = localStorage.getItem('user')

    if (cookieToken && savedUser) {
      try {
        token.value = cookieToken
        user.value = JSON.parse(savedUser)
        setPermissionsByRole(roleToString(user.value?.role))
        await getCurrentUser()
      } catch (error) {
        console.error('初始化认证状态失败:', error)
        await logout()
      }
    }
  }

  return {
    user,
    token,
    permissions,
    isAuthenticated,
    userRole,
    userName,
    login,
    logout,
    getCurrentUser,
    initAuth,
    hasPermission,
    hasRole
  }
})
