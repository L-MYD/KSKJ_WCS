import axios from 'axios'
import router from '@/router'
import Cookies from 'js-cookie'

/**
 * nan_T 2026-12-14：宁波 WCS 前端接口层。
 * 宁波后端统一响应为 { code, message }（message 内承载业务数据），
 * 任务/日志列表接口则直接返回 { list, total, page, pageSize }。
 * 这里统一转换成页面使用的 { code, message, data } 结构，页面无需感知后端差异。
 */
const api = axios.create({
  // 开发环境通过 vite 代理转发到 KSKJ_WCS 后端（默认 http://localhost:5080）
  baseURL: '/api',
  timeout: 15000,
  // 后端使用 Cookie 认证，必须携带凭证
  withCredentials: true
})

// 请求拦截器
api.interceptors.request.use(
  (config) => config,
  (error) => Promise.reject(error)
)

// 响应拦截器：统一包装为 { code, message, data }
api.interceptors.response.use(
  (response) => {
    const url = response.config.url || ''
    const body: any = response.data

    // 登录接口：后端返回 { code, message: { user, expiresIn } }，前端沿用 token+user 结构
    if (url.includes('/Login/login')) {
      if (body?.code === 200) {
        const payload = body.message || {}
        const user = payload.user || {}
        return {
          code: 200,
          message: '登录成功',
          data: {
            user: {
              id: user.id,
              userName: user.userName,
              role: Number(user.role ?? 2)
            },
            token: 'cookie-session',
            expiresIn: payload.expiresIn || 1800
          }
        }
      }
      return {
        code: body?.code ?? 500,
        message: typeof body?.message === 'string' ? body.message : '登录失败',
        data: null
      }
    }

    // 统一响应包装 ResponseMessage
    if (body && typeof body === 'object' && 'code' in body && 'message' in body) {
      const payload = body.message
      return {
        code: body.code,
        message: typeof payload === 'string' ? payload : '操作成功',
        data: typeof payload === 'string' ? null : payload
      }
    }

    // 原生分页/数组返回
    return { code: 200, message: '操作成功', data: body }
  },
  (error) => {
    if (error.response?.status === 401) {
      localStorage.removeItem('user')
      Cookies.remove('token')
      if (router.currentRoute.value.path !== '/login') {
        router.push('/login')
      }
    }
    return Promise.reject(error)
  }
)

/** 把后端 CamelCase 字段原样返回，页面自行转换大写；这里只保证分页结构一致 */
const wrapPage = (body: any) => {
  const list = Array.isArray(body?.list) ? body.list : (Array.isArray(body) ? body : [])
  return {
    code: 200,
    message: '操作成功',
    data: {
      list,
      total: body?.total ?? list.length,
      page: body?.page ?? 1,
      pageSize: body?.pageSize ?? list.length
    }
  }
}

// ==================== 认证 / 用户 ====================
export const authApi = {
  // nan_T 2026-12-14：字段与宁波后端 Login / LoginSqlModel 对齐
  login: (data: any): Promise<any> => api.post('/Login/login', {
    username: data.username,
    password: data.password,
    rememberme: !!data.remember
  }),
  register: (data: any): Promise<any> => api.post('/Login/register', {
    UserName: data.username,
    Password: data.password,
    UserRole: data.userrole,
    IsActive: '1'
  }),
  getList: (): Promise<any> => api.get('/Login/list'),
  update: (data: any): Promise<any> => api.put('/Login/update', data),
  delete: (id: number): Promise<any> => api.delete(`/Login/delete/${id}`),
  logout: (): Promise<any> => {
    Cookies.remove('token')
    Cookies.remove('user')
    return api.post('/Login/logout')
  },
  getCurrentUser: (): Promise<any> => api.get('/Login/current'),
  check: (): Promise<any> => api.get('/Login/check')
}

// ==================== 仪表盘 ====================
export const dashboardApi = {
  getStats: (): Promise<any> => api.get('/Data/stats'),
  getTaskStats: (): Promise<any> => api.get('/Data/task/stats'),
  getTaskTrend: (): Promise<any> => api.get('/Data/task-trend')
}

// ==================== 货位映射 ====================
export const storagelocationApi = {
  getList: (params: { keyword?: string; pageIndex?: number; pageSize?: number }): Promise<any> =>
    api.get('/Data/storagelocations', {
      params: {
        keyword: params.keyword,
        page: params.pageIndex ?? 1,
        pageSize: params.pageSize ?? 20
      }
    })
}

// ==================== 拣选待下发任务 ====================
export const sortingPendingApi = {
  // nan_T 2026-12-15：sorting_pending_task 表，TES 拣选口占满时排队等待补发的任务
  getList: (params?: any): Promise<any> => api.get('/Data/sorting-pending', { params }).then(res => wrapPage(res.data))
}

// ==================== 任务管理 ====================
export const taskApi = {
  getList: (params?: any): Promise<any> => api.get('/Data/task', { params }).then(res => wrapPage(res.data)),
  getListALL: (params?: any): Promise<any> => api.get('/Data/task', { params }).then(res => wrapPage(res.data)),
  getHistory: (params?: any): Promise<any> => api.get('/Data/task/history', { params }).then(res => wrapPage(res.data)),
  getRelatedTasks: (wmsTaskId: string, wcsId?: string): Promise<any> =>
    api.get('/Data/task/related', { params: { wmsTaskId, wcsId } }),
  forceUpdateTaskStatus: (data: { taskId: string | number; reason: string; userid: string }): Promise<any> =>
    api.post('/Data/force-update-task-status', data)
}

// ==================== 站点名称映射 ====================
export const stationNameApi = {
  getList: (): Promise<any> => api.get('/Data/station-names')
}

// ==================== WMS 上报 / 重发记录 ====================
export const wmsReportApi = {
  getList: (params?: any): Promise<any> => api.get('/Data/wms-report/records', { params }).then(res => wrapPage(res.data)),
  retry: (id: number): Promise<any> => api.post(`/Data/wms-report/retry/${id}`),
  retryModified: (id: number, requestJson: string): Promise<any> =>
    api.post(`/Data/wms-report/retry-modified/${id}`, { RequestJson: requestJson })
}

// ==================== 实时监控 ====================
export const monitoringApi = {
  // 牙叉机 6001 / 6004 实时状态（本项目只读取牙叉机，不展示 PLC 指令/DB 数据块）
  getForklifts: (): Promise<any> => api.get('/Data/forklifts'),
  // 站点流向/映射状态
  getStationStatus: (): Promise<any> => api.get('/Data/station-status'),
  // AGV 接驳口占用状态
  getAgvDocks: (): Promise<any> => api.get('/Data/agv-docks'),
  // 输送线可视化（保留原页面兼容）
  getConveyorStatus: (): Promise<any> => api.get('/Data/conveyor/status')
}

// ==================== 日志 / 异常 ====================
export const faultApi = {
  getSystemlogList: (params?: any): Promise<any> => api.get('/Data/system/log', { params }).then(res => wrapPage(res.data)),
  getweblogList: (params?: any): Promise<any> => api.get('/Data/web/log', { params }).then(res => wrapPage(res.data)),
  getwcsapilogList: (params?: any): Promise<any> => api.get('/Data/wcsapi/log', { params }).then(res => wrapPage(res.data)),
  getresendwcsapilogList: (params?: any): Promise<any> => api.get('/Data/resendwcsapi/log', { params }).then(res => wrapPage(res.data)),
  getTESorRCSlogList: (params?: any): Promise<any> => api.get('/Data/tesorrcs/log', { params }).then(res => wrapPage(res.data)),
  getplcList: (params?: any): Promise<any> => api.get('/Data/plc', { params }),
  getplclogList: (params?: any): Promise<any> => api.get('/Data/plc/log', { params }).then(res => wrapPage(res.data)),
  // 重发表（PLC/API 失败消息）
  getRetryMessages: (params?: any): Promise<any> => api.get('/Data/retry-messages', { params }).then(res => wrapPage(res.data)),
  retryMessage: (id: number): Promise<any> => api.post(`/Data/retry-messages/${id}/retry`),
  discardMessage: (id: number): Promise<any> => api.post(`/Data/retry-messages/${id}/discard`),
  resendApi: (data: { apiUrl: string; requestData: string; userid: string }): Promise<any> =>
    api.post('/Data/resend-api', data)
}

export default api
