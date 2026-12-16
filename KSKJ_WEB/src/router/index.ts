import { createRouter, createWebHashHistory } from 'vue-router'
import type { RouteRecordRaw } from 'vue-router'
import Cookies from 'js-cookie'

const routes: RouteRecordRaw[] = [
  {
    path: '/login',
    name: 'Login',
    component: () => import('@/views/Login.vue'),
    meta: {
      title: '登录',
      requiresAuth: false
    }
  },
  {
    path: '/',
    redirect: '/dashboard'
  },
  {
    path: '/dashboard',
    component: () => import('@/views/Layout.vue'),
    children: [
      {
        path: '',
        name: 'Dashboard',
        component: () => import('@/views/Dashboard.vue'),
        meta: {
          title: '数据监控',
          requiresAuth: true
        }
      },
      {
        path: '/profile',
        name: 'Profile',
        component: () => import('@/views/User/ProFile.vue'),
        meta: {
          title: '个人设置',
          requiresAuth: true
        }
      },
      {
        path: '/adminuser',
        name: 'AdminUser',
        component: () => import('@/views/User/AdminUser.vue'),
        meta: {
          title: '用户管理',
          requiresAuth: true
        }
      },
      {
        path: '/task',
        name: 'Task',
        component: () => import('@/views/Task/index.vue'),
        meta: {
          title: '任务管理',
          requiresAuth: true
        },
        children: [
          {
            path: '',
            redirect: '/task/monitoring'
          },
          {
            path: 'monitoring',
            name: 'TaskMonitoring',
            component: () => import('@/views/Task/components/TaskMonitoring.vue'),
            meta: { title: '执行监控' }
          },
          {
            path: 'history',
            name: 'TaskHistory',
            component: () => import('@/views/Task/components/TaskHistory.vue'),
            meta: { title: '历史记录' }
          },
          {
            // nan_T 2026-12-14：WMS 上报/失败重发记录
            path: 'wmsReport',
            name: 'TaskWmsReport',
            component: () => import('@/views/Task/components/WmsReport.vue'),
            meta: { title: 'WMS上报记录' }
          },
          {
            // nan_T 2026-12-15：拣选待下发任务（sorting_pending_task）
            path: 'sortingPending',
            name: 'TaskSortingPending',
            component: () => import('@/views/Task/components/SortingPending.vue'),
            meta: { title: '拣选待下发' }
          }
        ]
      },
      {
        path: '/draw',
        name: 'Draw',
        component: () => import('@/views/Draw/index.vue'),
        meta: {
          title: '实时监控',
          requiresAuth: true
        }
      },
      {
        path: '/error',
        name: 'Error',
        component: () => import('@/views/Error/index.vue'),
        meta: {
          title: '异常处理',
          requiresAuth: true
        }
      },
      {
        path: '/log',
        name: 'LOG',
        component: () => import('@/views/Fault/Logindex.vue'),
        meta: {
          title: '日志管理',
          requiresAuth: true
        },
        children: [
          {
            path: '',
            redirect: '/log/system'
          },
          {
            path: 'system',
            name: 'System',
            component: () => import('@/views/Fault/Systemindex.vue'),
            meta: { title: '系统日志管理' }
          },
          {
            path: 'web',
            name: 'WEB',
            component: () => import('@/views/Fault/WEBindex.vue'),
            meta: { title: 'WEB日志管理' }
          },
          {
            path: 'api',
            name: 'API',
            component: () => import('@/views/Fault/WCSAPIindex.vue'),
            meta: { title: 'WCS-API日志管理' }
          },
          {
            // nan_T 2026-12-16：补齐 TES/RCS 与 PLC 两个日志页面的路由（tab 已存在但路由缺失，点击后空白）
            path: 'tesorrcs',
            name: 'TESorRCS',
            component: () => import('@/views/Fault/TESorRCSindex.vue'),
            meta: { title: 'TES/RCS日志管理' }
          },
          {
            path: 'plc',
            name: 'PLCLog',
            component: () => import('@/views/Fault/PLCindex.vue'),
            meta: { title: 'PLC日志管理' }
          }
        ]
      }
    ]
  }
]

const router = createRouter({
  history: createWebHashHistory(),
  routes
})

// 路由守卫
router.beforeEach((to, from, next) => {
  const token = Cookies.get('token')
  const isAuthenticated = !!token

  if (to.meta.title) {
    document.title = `宁波WCS仓储控制系统-${to.meta.title}`
  }

  if (to.meta.requiresAuth && !isAuthenticated) {
    next({
      path: '/login',
      query: { redirect: to.fullPath }
    })
  } else if (to.path === '/login' && isAuthenticated) {
    const redirect = from.query.redirect || '/'
    next(redirect as string)
  } else {
    next()
  }
})

export default router
