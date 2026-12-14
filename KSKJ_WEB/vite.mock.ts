import type { Plugin } from 'vite'

/**
 * nan_T 2026-12-15：本地开发 Mock 插件（仅 `vite --mode mock` 时启用）。
 * 不连接现场 WCS/TES/WMS 与数据库，直接返回与宁波后端结构一致的示例数据，
 * 用于酒店/离线环境检查前端页面、路由、表格、图表和交互。
 * 生产构建不会包含本文件中的任何逻辑。
 */

const ok = (message: any) => ({ code: 200, message })
const page = (list: any[]) => ({ list, total: list.length, page: 1, pageSize: list.length })

const users = [
  { id: 1, userName: 'admin', userRole: '0', isActive: '1', lastLoginTime: '2026-12-15T08:30:00' },
  { id: 2, userName: 'operator01', userRole: '1', isActive: '1', lastLoginTime: '2026-12-15T08:10:00' },
  { id: 3, userName: 'viewer01', userRole: '2', isActive: '1', lastLoginTime: '2026-12-14T17:20:00' },
  { id: 4, userName: 'operator02', userRole: '1', isActive: '0', lastLoginTime: '2026-12-10T09:00:00' }
]

const tasks = [
  {
    id: 1, wcsId: 'WCS20261215001', tesTaskID: 'T10001', wmsTaskID: 'WMS-20261215-001',
    wmsTaskType: '出库任务', currentPosition: 'A-01-01-01', statu: '输送机出库完成',
    creationTime: '2026-12-15T08:35:12', completionTime: '2026-12-15T08:41:30',
    targetLocation: '6001', podid: 'TP0001'
  },
  {
    id: 2, wcsId: 'WCS20261215002', tesTaskID: 'T10002', wmsTaskID: 'WMS-20261215-002',
    wmsTaskType: '入库任务', currentPosition: '6002', statu: '通道请求深度',
    creationTime: '2026-12-15T08:42:03', completionTime: null,
    targetLocation: 'A-02-03-02', podid: 'TP0002'
  },
  {
    id: 3, wcsId: 'WCS20261215003', tesTaskID: 'T10003', wmsTaskID: 'WMS-20261215-003',
    wmsTaskType: '拣选出库任务', currentPosition: 'B-01-02-01', statu: '到达拣选点',
    creationTime: '2026-12-15T08:50:20', completionTime: '2026-12-15T08:58:10',
    targetLocation: '6011', podid: 'TP0003'
  },
  {
    id: 4, wcsId: 'WCS20261215004', tesTaskID: 'T10004', wmsTaskID: 'WMS-20261215-004',
    wmsTaskType: '紧急出库任务', currentPosition: 'C-03-01-01', statu: '待执行',
    creationTime: '2026-12-15T09:01:12', completionTime: null,
    targetLocation: '6012', podid: 'TP0004'
  },
  {
    id: 5, wcsId: 'WCS20261215005', tesTaskID: 'T10005', wmsTaskID: 'WMS-20261215-005',
    wmsTaskType: '回库任务', currentPosition: '6011', statu: '入库开始执行',
    creationTime: '2026-12-15T09:05:40', completionTime: null,
    targetLocation: 'A-03-02-01', podid: 'TP0003'
  },
  {
    id: 6, wcsId: 'WCS20261215006', tesTaskID: 'T10006', wmsTaskID: 'WMS-20261215-006',
    wmsTaskType: '出库任务', currentPosition: 'D-01-01-02', statu: '空取货',
    creationTime: '2026-12-15T09:10:05', completionTime: '2026-12-15T09:12:44',
    targetLocation: '6004', podid: 'TP0005'
  },
  {
    id: 7, wcsId: 'WCS20261215007', tesTaskID: 'T10007', wmsTaskID: 'WMS-20261215-007',
    wmsTaskType: '入库任务', currentPosition: '6005', statu: '托盘入库完毕',
    creationTime: '2026-12-15T07:55:18', completionTime: '2026-12-15T08:12:50',
    targetLocation: 'A-01-02-03', podid: 'TP0006'
  },
  {
    id: 8, wcsId: 'WCS20261215008', tesTaskID: 'T10008', wmsTaskID: 'WMS-20261215-008',
    wmsTaskType: '出库任务', currentPosition: 'E-02-01-01', statu: '其它异常',
    creationTime: '2026-12-15T09:15:00', completionTime: '2026-12-15T09:16:20',
    targetLocation: '6001', podid: 'TP0007'
  }
]

const logs = Array.from({ length: 24 }).map((_, i) => {
  const level = i % 7 === 0 ? 'ERROR' : i % 5 === 0 ? 'WARN' : 'INFO'
  const types = ['系统日志', '操作日志', '接口日志', 'PLC日志', 'TES日志']
  return {
    id: 1000 + i,
    userType: i % 3 === 0 ? 'web' : i % 3 === 1 ? 'api' : 'plc',
    logType: types[i % types.length],
    level,
    message: level === 'ERROR' ? `示例异常日志 ${i + 1}：TES接口超时` : `示例运行日志 ${i + 1}`,
    module: i % 3 === 1 ? 'ToTesApiService' : i % 3 === 2 ? 'PLCService' : 'Task',
    operation: i % 3 === 1 ? 'CreateMoveTask' : i % 3 === 2 ? 'Recv—DB5' : '任务查询',
    details: `容器号：TP000${(i % 7) + 1}，示例详情内容，用于检查日志详情弹窗与容器号高亮。`,
    userId: i % 3 === 0 ? 'admin' : 'system',
    ipAddress: '192.168.4.238',
    createTime: `2026-12-15T${String(8 + Math.floor(i / 6)).padStart(2, '0')}:${String((i * 7) % 60).padStart(2, '0')}:00`
  }
})

const retryMessages = [
  {
    id: 1, source: 'API', msgType: 'WCSTaskFinish', targetUrl: 'http://wms.local/api/WMS/WCSTaskFinish',
    payload: '{"WcsId":"WCS20261215001","WmsId":"WMS-20261215-001","Palno":"TP0001","Statu":"FO"}',
    bizKey: 'WMS-20261215-001', status: 0, retryCount: 1, maxRetry: 5,
    nextRetryTime: '2026-12-15T09:30:00', lastError: 'HTTP 500: 上游超时',
    createTime: '2026-12-15T09:20:00', updateTime: '2026-12-15T09:21:00'
  },
  {
    id: 2, source: 'PLC', msgType: 'DB4写', targetUrl: null,
    payload: '{"plcip":"192.168.4.53","db":100,"start":0,"length":76,"hex":"..."}',
    bizKey: 'Station:6002/BoxID:TP0002', status: 0, retryCount: 2, maxRetry: 5,
    nextRetryTime: '2026-12-15T09:31:00', lastError: 'DBWrite ErrorCode:5',
    createTime: '2026-12-15T09:18:00', updateTime: '2026-12-15T09:19:00'
  },
  {
    id: 3, source: 'API', msgType: 'PalnoApply', targetUrl: 'http://wms.local/api/WMS/PalnoApply',
    payload: '{"WcsId":"WCS20261215002","Palno":"TP0002"}',
    bizKey: 'TP0002', status: 1, retryCount: 1, maxRetry: 5,
    nextRetryTime: '2026-12-15T09:00:00', lastError: null,
    createTime: '2026-12-15T08:55:00', updateTime: '2026-12-15T08:56:00'
  },
  {
    id: 4, source: 'API', msgType: 'PalnoRelease', targetUrl: 'http://wms.local/api/WMS/PalnoRelease',
    payload: '{"OutPort":"OUT01","WcsId":"WCS20261215001"}',
    bizKey: 'WCS20261215001', status: 2, retryCount: 5, maxRetry: 5,
    nextRetryTime: '2026-12-15T09:40:00', lastError: '未查询到 OUT01 的整托出库任务',
    createTime: '2026-12-15T08:45:00', updateTime: '2026-12-15T09:00:00'
  }
]

const wmsReports = retryMessages
  .filter(item => item.source === 'API')
  .map(item => ({
    id: item.id,
    wmsTaskID: item.bizKey,
    messType: item.msgType,
    category: item.status === 1 ? '上报' : '补发',
    loadUnitId: item.msgType === 'PalnoRelease' ? '' : (item.payload.match(/"Palno":"([^"]+)"/)?.[1] || ''),
    operationName: item.msgType,
    reportResult: item.status === 1 ? 'succe' : 'fail',
    resultDesc: item.status === 1 ? '发送成功' : item.lastError,
    requestJson: item.payload,
    retryCount: item.retryCount,
    maxRetry: item.maxRetry,
    status: item.status,
    createTime: item.createTime
  }))

const stations = [
  { stationCode: '6001', status: '出库', wmsStationName: 'OUT01', tesCheckName: '6002', isEmergencyOutbound: false },
  { stationCode: '6004', status: '出库', wmsStationName: 'OUT02', tesCheckName: '6005', isEmergencyOutbound: false },
  { stationCode: '6002', status: '入库', wmsStationName: 'IN01', tesCheckName: '6002', isEmergencyOutbound: false },
  { stationCode: '6005', status: '入库', wmsStationName: 'IN02', tesCheckName: '6005', isEmergencyOutbound: false },
  { stationCode: '6011', status: '占用', wmsStationName: 'OUT04', tesCheckName: '6011', isEmergencyOutbound: false },
  { stationCode: '6012', status: '预占', wmsStationName: 'OUT05', tesCheckName: '6012', isEmergencyOutbound: true },
  { stationCode: '6013', status: '空闲', wmsStationName: 'OUT06', tesCheckName: '6013', isEmergencyOutbound: false },
  { stationCode: '6014', status: '空闲', wmsStationName: 'OUT07', tesCheckName: '6014', isEmergencyOutbound: false }
]

const agvDocks = [
  { id: 1, psStationCode: 'PS-01', agvStationCode: 'AGV-01', stationName: '一号入库接驳口', stationStatu: 11, occupyStatus: 2, podid: 'TP0002' },
  { id: 2, psStationCode: 'PS-02', agvStationCode: 'AGV-02', stationName: '二号入库接驳口', stationStatu: 11, occupyStatus: 3, podid: '' },
  { id: 3, psStationCode: 'PS-03', agvStationCode: 'AGV-03', stationName: '一号出库接驳口', stationStatu: 12, occupyStatus: 1, podid: '' },
  { id: 4, psStationCode: 'PS-04', agvStationCode: 'AGV-04', stationName: '二号出库接驳口', stationStatu: 12, occupyStatus: 3, podid: '' }
]

const forklifts = [
  { forkliftCode: '6001', isHigh: false, isLow: true, canPickup: true, canPlace: false, palno: 'TP0001' },
  { forkliftCode: '6004', isHigh: false, isLow: true, canPickup: true, canPlace: false, palno: '' }
]

const storageLocations = [
  { location: 'A-01-01-01', originalcode: '01-01-01', wmsreference: 'A010101', podID: 'TP0001' },
  { location: 'A-01-02-03', originalcode: '01-02-03', wmsreference: 'A010203', podID: 'TP0006' },
  { location: 'A-02-03-02', originalcode: '02-03-02', wmsreference: 'A020302', podID: 'TP0002' },
  { location: 'B-01-02-01', originalcode: '01-02-01', wmsreference: 'B010201', podID: 'TP0003' },
  { location: 'C-03-01-01', originalcode: '03-01-01', wmsreference: 'C030101', podID: 'TP0004' }
]

const plcList = [
  { dataGuid: 'PLC-DEMO-01', plcIP: '192.168.4.53', plcSymbol: '输送线PLC', db4Num: 100, db5Num: 101, db6Num: 102, db4Len: 76, db5Len: 76, db6Len: 140, rack: 0, slot: 1, recvState: 0, sendState: 0 }
]

const taskStats = {
  total: tasks.length,
  pending: 2,
  executing: 2,
  completed: 3,
  failed: 1,
  inboundUnfinished: 1,
  outboundUnfinished: 2
}

function sendJson(res: any, payload: any, status = 200) {
  res.statusCode = status
  res.setHeader('Content-Type', 'application/json; charset=utf-8')
  res.setHeader('Cache-Control', 'no-store')
  res.end(JSON.stringify(payload))
}

export function mockApiPlugin(): Plugin {
  return {
    name: 'kskj-dev-mock-api',
    configureServer(server) {
      server.middlewares.use('/api', (req: any, res: any, next: any) => {
        const method = (req.method || 'GET').toUpperCase()
        const rawUrl = req.url || '/'
        const path = rawUrl.split('?')[0]

        // 登录：返回与宁波后端 ResponseMessage 一致的结构
        if (path === '/Login/login' && method === 'POST') {
          return sendJson(res, {
            code: 200,
            message: {
              user: { id: 1, userName: 'admin', role: 0 },
              expiresIn: 1800
            }
          })
        }
        if (path === '/Login/current') {
          return sendJson(res, ok({ userName: 'admin', isAuthenticated: true, userId: '1', role: '0', loginTime: '2026-12-15 08:30:00' }))
        }
        if (path === '/Login/check') {
          return sendJson(res, ok({ isAuthenticated: true, userName: 'admin' }))
        }
        if (path === '/Login/list') {
          return sendJson(res, ok(users))
        }
        if (path === '/Login/logout' || path === '/Login/update' || path === '/Login/register' || path.startsWith('/Login/delete/')) {
          return sendJson(res, ok({ success: true, message: 'Mock 操作成功' }))
        }

        // 仪表盘
        if (path === '/Data/stats') {
          return sendJson(res, ok({
            tasks: taskStats,
            faults: { open: retryMessages.filter(item => item.status !== 1).length },
            plc: { connected: true }
          }))
        }
        if (path === '/Data/task/stats') {
          return sendJson(res, ok(taskStats))
        }
        if (path === '/Data/task-trend') {
          return sendJson(res, ok({
            dates: ['12-09', '12-10', '12-11', '12-12', '12-13', '12-14', '12-15'],
            created: [12, 18, 15, 22, 19, 25, tasks.length],
            completed: [10, 16, 14, 20, 18, 23, 3],
            inbound: [6, 9, 7, 11, 9, 12, 3],
            outbound: [6, 9, 8, 11, 10, 13, 5]
          }))
        }

        // 任务
        if (path === '/Data/task' || path === '/Data/task/history') {
          return sendJson(res, page(tasks))
        }
        if (path === '/Data/task/related') {
          return sendJson(res, ok(tasks.slice(0, 3)))
        }
        if (path === '/Data/force-update-task-status') {
          return sendJson(res, ok({ success: true, message: 'Mock 强制完成成功' }))
        }

        // 货位映射
        if (path === '/Data/storagelocations') {
          return sendJson(res, page(storageLocations))
        }

        // 日志
        if (path.endsWith('/log') || path === '/Data/system/log' || path === '/Data/web/log'
          || path === '/Data/wcsapi/log' || path === '/Data/plc/log'
          || path === '/Data/tesorrcs/log' || path === '/Data/resendwcsapi/log') {
          let filtered = logs
          if (path === '/Data/system/log') filtered = logs.filter(item => item.logType === '系统日志')
          if (path === '/Data/web/log') filtered = logs.filter(item => item.logType === '操作日志')
          if (path === '/Data/wcsapi/log' || path === '/Data/resendwcsapi/log') filtered = logs.filter(item => item.logType === '接口日志')
          if (path === '/Data/plc/log') filtered = logs.filter(item => item.logType === 'PLC日志')
          if (path === '/Data/tesorrcs/log') filtered = logs.filter(item => item.logType === 'TES日志')
          return sendJson(res, page(filtered.length > 0 ? filtered : logs))
        }

        // 失败消息重发表 / WMS 上报记录
        if (path === '/Data/retry-messages') {
          return sendJson(res, page(retryMessages))
        }
        if (path === '/Data/wms-report/records') {
          return sendJson(res, page(wmsReports))
        }
        if (path.match(/^\/Data\/retry-messages\/\d+\/(retry|discard)$/)
          || path.match(/^\/Data\/wms-report\/retry(-modified)?\/\d+$/)) {
          return sendJson(res, ok({ success: true, message: 'Mock 重发成功' }))
        }
        if (path === '/Data/resend-api') {
          return sendJson(res, ok({ success: true, message: 'Mock 重发成功', response: '{"msgType":"S"}' }))
        }

        // 实时监控
        if (path === '/Data/plc-status') {
          return sendJson(res, ok({
            connected: true,
            plcIp: '192.168.4.53',
            db5: '0=0 1=0 2=84 3=79 ... (Mock DB5 快照)',
            db6: '0=0 1=0 2=84 3=80 ... (Mock DB6 快照)',
            readTime: '2026-12-15 09:30:00'
          }))
        }
        if (path === '/Data/forklifts') {
          return sendJson(res, ok(forklifts))
        }
        if (path === '/Data/station-status' || path === '/Data/station-names') {
          return sendJson(res, ok(stations))
        }
        if (path === '/Data/agv-docks') {
          return sendJson(res, ok(agvDocks))
        }
        if (path === '/Data/conveyor/status') {
          return sendJson(res, ok([]))
        }
        if (path === '/Data/plc') {
          return sendJson(res, page(plcList))
        }

        // 未匹配接口统一返回成功空数据，避免页面因 Mock 缺失接口而报错
        return sendJson(res, ok(null))
      })
    }
  }
}
