<template>
  <div class="layout-container">
    <!-- 头部 -->
    <div class="layout-header" v-if="!fullscreenStore.isFullscreen">
      <div class="header-left">
        <h2>宁波WCS仓储控制系统</h2>
        <div class="system-status" v-if="userRole === 0">
          <el-tag type="success" size="small">管理权限</el-tag>
        </div>
      </div>
      <div class="header-right">
        <el-space>
          <el-badge :value="faultCount" :hidden="faultCount === 0">
            <el-button type="text" @click="$router.push('/log/system')">
              <el-icon><Warning /></el-icon>
              故障告警
            </el-button>
          </el-badge>
          <el-dropdown @command="handleUserCommand">
            <el-button type="text">
              <el-icon><User /></el-icon>
              {{ userName }}
              <el-tag 
                v-if="userRole !== undefined" 
                :type="getRoleType(userRole)" 
                size="small" 
                style="margin-left: 8px;"
              >
                {{ getRoleText(userRole) }}
              </el-tag>
              <el-icon><ArrowDown /></el-icon>
            </el-button>
            <template #dropdown>
              <el-dropdown-menu>
                <el-dropdown-item command="profile">
                  <el-icon><User /></el-icon>
                  个人设置
                </el-dropdown-item>
                <el-dropdown-item 
                  v-if="userRole === 0" 
                  command="admin"
                  @click="$router.push('/user/AdminUser')"
                >
                  <el-icon><Setting /></el-icon>
                  用户管理
                </el-dropdown-item>
                <el-dropdown-item command="logout" divided>
                  <el-icon><SwitchButton /></el-icon>
                  退出登录
                </el-dropdown-item>
              </el-dropdown-menu>
            </template>
          </el-dropdown>
        </el-space>
      </div>
    </div>

    <!-- 内容区域 -->
    <div class="layout-content">
      <!-- 侧边栏 -->
      <div class="layout-sidebar" v-if="!fullscreenStore.isFullscreen && filteredMenu.length > 0">
        <el-menu
          :default-active="activeMenu"
          router
          background-color="#f0f2f5"
          text-color="#333"
          active-text-color="#1890ff"
        >
          <!-- 动态渲染菜单 -->
          <template v-for="item in filteredMenu" :key="item.index">
            <!-- 有子菜单的情况 -->
            <el-sub-menu 
              v-if="item.children && item.children.length > 0" 
              :index="item.index"
            >
              <template #title>
                <el-icon>
                  <component :is="item.icon" />
                </el-icon>
                <span>{{ item.title }}</span>
                <el-badge 
                  v-if="item.badgeKey === 'fault' && faultCount > 0" 
                  :value="faultCount" 
                  class="fault-badge" 
                />
              </template>
              <el-menu-item 
                v-for="child in item.children" 
                :key="child.index" 
                :index="child.index"
              >
                <el-icon>
                  <component :is="child.icon" />
                </el-icon>
                <span>{{ child.title }}</span>
              </el-menu-item>
            </el-sub-menu>
            
            <!-- 没有子菜单的情况 -->
            <el-menu-item 
              v-else 
              :index="item.index"
            >
              <el-icon>
                <component :is="item.icon" />
              </el-icon>
              <span>{{ item.title }}</span>
              <el-badge 
                v-if="item.badgeKey === 'fault' && faultCount > 0" 
                :value="faultCount" 
                class="fault-badge" 
              />
            </el-menu-item>
          </template>
        </el-menu>
      </div>

      <!-- 如果没有菜单，显示提示 -->
      <div v-if="!fullscreenStore.isFullscreen && filteredMenu.length === 0" class="no-menu">
        <el-empty description="没有可用的菜单权限" />
      </div>

      <!-- 主内容 -->
      <div class="layout-main" :class="{ 'fullscreen-main': fullscreenStore.isFullscreen }">
        <router-view />
      </div>
    </div>
  </div>
</template>
<script setup lang="ts">
import { ref, onMounted, computed, watch } from 'vue'
import { useRouter, useRoute } from 'vue-router'
import { ElMessage, ElMessageBox } from 'element-plus'
import { dashboardApi } from '@/api'
import { useAuthStore } from '@/stores/auth'
import Cookies from 'js-cookie'
import { useFullscreenStore } from '@/stores/fullscreen'
import {
  Odometer,
  Warning,
  User,
  ArrowDown,
  SwitchButton,
  Van,
  List,
  Monitor,
  Clock,
  Document,
  Setting,
  Connection,
  Link,
  Help,
  Position,
  View,
  Goods,
  Grid,
  Operation,
  Plus,
  Tools
} from '@element-plus/icons-vue'

const router = useRouter()
const route = useRoute()
const authStore = useAuthStore()
const faultCount = ref(0)
const fullscreenStore = useFullscreenStore()

// 开发环境标识 - 使用 process.env.NODE_ENV 或 window.location.hostname
const isDevelopment = computed(() => {
  // 方法1: 使用 process.env.NODE_ENV (适用于构建工具)
  if (typeof process !== 'undefined' && process.env?.NODE_ENV) {
    return process.env.NODE_ENV === 'development'
  }
  
  // 方法2: 检查当前域名或 URL
  if (typeof window !== 'undefined') {
    return window.location.hostname === 'localhost' || 
           window.location.hostname === '127.0.0.1' ||
           window.location.hostname.includes('dev-') ||
           window.location.hostname.includes('local-')
  }
  
  // 方法3: 尝试使用 import.meta.env (如果有类型定义)
  try {
    return (import.meta as any).env?.MODE === 'development'
  } catch (e) {
    return false
  }
})

// 从cookie中获取用户数据
const userData = computed(() => {
  try {
    const userCookie = Cookies.get('user')
    console.log('User Cookie:', userCookie) // 调试
    return userCookie ? JSON.parse(userCookie) : null
  } catch (error) {
    console.error('解析用户数据失败:', error)
    return null
  }
})

// 用户名
const userName = computed(() => {
  const name = userData.value?.userName || authStore.userName || '未知用户'
  console.log('用户名:', name) // 调试
  return name
})

// 用户角色 - 确保正确处理
const userRole = computed(() => {
  const role = userData.value?.role ?? authStore.userRole ?? 2 // 默认给观察员权限
  console.log('用户角色:', role, '类型:', typeof role) // 调试
  return typeof role === 'string' ? parseInt(role) : role
})

// 获取角色文本
const getRoleText = (role: number | string) => {
  const roleNum = typeof role === 'string' ? parseInt(role) : role
  const map: Record<number, string> = {
    0: '管理员',
    1: '操作员',
    2: '观察员',
  }
  return map[roleNum] || `角色${role}`
}

// 获取角色类型
const getRoleType = (role: number | string) => {
  const roleNum = typeof role === 'string' ? parseInt(role) : role
  const map: Record<number, string> = {
    0: 'danger',
    1: 'warning',
    2: 'info',
  }
  return map[roleNum] || 'info'
}

// 菜单定义接口
interface MenuItem {
  index: string
  title: string
  icon: any
  roles: number[] // 允许访问的角色数组
  children?: MenuItem[]
  badgeKey?: string // 徽标key，用于显示计数
}

// 完整菜单配置（管理员可看到所有菜单）
const fullMenuConfig: MenuItem[] = [
  {
    index: '/dashboard',
    title: '数据监控',
    icon: Odometer,
    roles: [0, 1, 2]
  },
  {
    index: '/draw',
    title: '实时监控',
    icon: Warning,
    roles: [0, 1, 2],
    badgeKey: 'fault'
  },
  // {
  //   index: '/car',
  //   title: '载具管理',
  //   icon: Van,
  //   roles: [0, 1, 2], // 允许所有角色查看载具管理
  //   children: [
  //     {
  //       index: '/car/agv',
  //       title: 'AGV管理',
  //       icon: Help,
  //       roles: [0, 1] // 只有管理员和操作员可以管理
  //     },
  //     {
  //       index: '/car/ps',
  //       title: 'PS管理',
  //       icon: Van,
  //       roles: [0, 1] // 只有管理员和操作员可以管理
  //     }
  //   ]
  // },
  {
    index: '/task',
    title: '任务管理',
    icon: List,
    roles: [0, 1, 2], // 允许所有角色查看任务管理
    children: [
      {
        index: '/task/monitoring',
        title: '执行监控',
        icon: Monitor,
        roles: [0, 1] // 只有管理员和操作员可以监控
      },
      {
        index: '/task/history',
        title: '历史记录',
        icon: Clock,
        roles: [0, 1, 2] // 所有角色都可以查看历史
      },
      {
        // nan_T 2026-12-14：WMS 上报记录
        index: '/task/wmsReport',
        title: 'WMS上报记录',
        icon: Document,
        roles: [0, 1, 2]
      },
      {
        // nan_T 2026-12-15：拣选待下发任务（sorting_pending_task）
        index: '/task/sortingPending',
        title: '拣选待下发',
        icon: Operation,
        roles: [0, 1, 2]
      }
      // nan_T 2026-12-14：宁波项目无紧急任务下发接口，紧急任务入口已移除
    ]
  },
  {
    index: '/error',
    title: '异常处理',
    icon: Warning,
    roles: [0, 1], // 观察员不能处理异常
    badgeKey: 'fault'
  },
  {
    index: '/log',
    title: '日志管理',
    icon: Document,
    roles: [0], // 只有管理员可以查看日志
    children: [
      {
        index: '/log/system',
        title: '系统日志管理',
        icon: Setting,
        roles: [0]
      },
      {
        index: '/log/web',
        title: 'WEB日志管理',
        icon: Monitor,
        roles: [0]
      },
      {
        index: '/log/api',
        title: 'WCS-API日志管理',
        icon: Link,
        roles: [0]
      }
    ]
  },
]

// 根据用户角色过滤菜单
const filteredMenu = computed(() => {
  const currentRole = userRole.value
  console.log('过滤菜单，当前角色:', currentRole, '类型:', typeof currentRole)
  
  const filterMenuItems = (items: MenuItem[]): MenuItem[] => {
    const result: MenuItem[] = []
    
    items.forEach(item => {
      // 检查当前角色是否在允许的角色列表中
      if (item.roles.includes(currentRole)) {
        const menuItem: MenuItem = { ...item }
        
        // 如果有子菜单，递归过滤
        if (item.children && item.children.length > 0) {
          const filteredChildren = filterMenuItems(item.children)
          if (filteredChildren.length > 0) {
            menuItem.children = filteredChildren
            result.push(menuItem)
          }
        } else {
          // 没有子菜单，直接添加
          result.push(menuItem)
        }
      }
    })
    
    return result
  }
  
  const menu = filterMenuItems(fullMenuConfig)
  console.log('过滤后的菜单:', menu)
  return menu
})

// 获取当前路由对应的菜单项
const activeMenu = computed(() => {
  return route.path
})

const loadFaultCount = async () => {
  try {
    const response = await dashboardApi.getStats()
    faultCount.value = response.data.faults.open
    console.log('故障数量:', faultCount.value) // 调试
  } catch (error) {
    console.error('加载故障数量失败:', error)
  }
}

// 处理用户下拉菜单命令
const handleUserCommand = async (command: string) => {
  switch (command) {
    case 'profile':
      router.push('/profile')
      break
    case 'admin':
      if (userRole.value === 0) {
        router.push('/adminuser')
      }
      break
    case 'logout':
      try {
        await ElMessageBox.confirm(
          '确定要退出登录吗？',
          '确认退出',
          {
            confirmButtonText: '确定',
            cancelButtonText: '取消',
            type: 'warning'
          }
        )
        await authStore.logout()
        router.push('/login')
      } catch (error) {
        if (error !== 'cancel') {
          console.error('退出登录失败:', error)
        }
      }
      break
  }
}

// 检查全屏状态
watch(() => fullscreenStore.isFullscreen, (value) => {
  console.log('全屏状态变化:', value)
})

onMounted(() => {
  console.log('布局组件已挂载')
  console.log('用户数据:', userData.value)
  console.log('用户角色:', userRole.value)
  console.log('过滤后的菜单:', filteredMenu.value)
  
  loadFaultCount()
  // 每30秒刷新一次故障数量
  setInterval(loadFaultCount, 30000)
})
</script>