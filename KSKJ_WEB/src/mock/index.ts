import Mock from 'mockjs'
import type { AGV, AGVRealTimeStatus, ChargingStation, ChargingRecord, ChargingScheduleTask, Task, Container, Shelf, Fault, DashboardStats, User, LoginRequest, LoginResponse } from '@/types'

// 确认Mock模块加载
console.log('🚀 Mock模块已加载')

// 配置Mock
Mock.setup({
  timeout: '200-600'
})

console.log('📡 Mock API接口已配置')

// 生成AGV数据
const generateAGVs = (): AGV[] => {
  return Mock.mock({
    'list|10': [{
      'id|+1': 1,
      name: () => `AGV-${Mock.Random.string('number', 3)}`,
      'status|1': ['online', 'offline', 'charging', 'working', 'idle', 'error', 'maintenance'],
      'battery|20-100': 80,
      position: {
        'x|1-1000': 500,
        'y|1-800': 400,
        'floor|1-3': 1,
        'angle|0-360': 180
      },
      currentTask: () => Mock.Random.boolean() ? `TASK-${Mock.Random.string('number', 6)}` : undefined,
      'speed|0-50': 25,
      'maxSpeed|40-60': 50,
      'acceleration|5-15': 10,
      lastUpdate: () => Mock.Random.datetime('yyyy-MM-dd HH:mm:ss'),
      'model|1': ['AGV-Pro-2000', 'AGV-Lite-1500', 'AGV-Heavy-3000'],
      serialNumber: () => Mock.Random.string('upper', 2) + Mock.Random.string('number', 8),
      'firmware|1': ['v2.1.3', 'v2.1.4', 'v2.2.0'],
      ip: () => Mock.Random.ip(),
      'signal|60-100': 85,
      'temperature|20-45': 32,
      'loadWeight|0-500': 150,
      'maxLoadWeight|300-800': 500,
      'totalDistance|1000-50000': 25000,
      'totalRunTime|500-5000': 2500,
      errorCode: () => Mock.Random.boolean() ? `E${Mock.Random.string('number', 3)}` : undefined,
      errorMessage: () => Mock.Random.boolean() ? Mock.Random.csentence(5, 15) : undefined,
      sensors: {
        'lidar|1': [true, false],
        'camera|1': [true, false],
        'ultrasonic|1': [true, false],
        'emergency|1': [true, false]
      },
      statistics: {
        'tasksCompleted|50-500': 250,
        'tasksToday|0-20': 8,
        'averageSpeed|20-40': 30,
        'efficiency|70-95': 85
      },
      maintenance: {
        lastMaintenance: () => Mock.Random.datetime('yyyy-MM-dd'),
        nextMaintenance: () => Mock.Random.datetime('yyyy-MM-dd'),
        'maintenanceLevel|1': ['good', 'warning', 'critical']
      }
    }]
  }).list.map((item: any) => ({
    ...item,
    id: `AGV-${String(item.id).padStart(3, '0')}`
  }))
}

// 生成充电桩数据
const generateChargingStations = (): ChargingStation[] => {
  return Mock.mock({
    'list|8': [{
      'id|+1': 1,
      name: () => `充电桩-${Mock.Random.string('number', 2)}`,
      'status|1': ['available', 'occupied', 'maintenance', 'error', 'offline'],
      agvId: () => Mock.Random.boolean() ? `AGV-${Mock.Random.string('number', 3)}` : undefined,
      'power|0-100': 85,
      'voltage|220-240': 230,
      'current|0-50': 25,
      position: {
        'x|1-1000': 500,
        'y|1-800': 400,
        'floor|1-3': 1
      },
      // 新增监控字段
      'model|1': ['CS-Pro-5000', 'CS-Fast-3000', 'CS-Standard-2000'],
      serialNumber: () => Mock.Random.string('upper', 2) + Mock.Random.string('number', 8),
      'firmware|1': ['v3.1.2', 'v3.1.3', 'v3.2.0'],
      ip: () => Mock.Random.ip(),
      'maxPower|3000-7000': 5000,
      'efficiency|85-98': 92,
      'temperature|20-45': 32,
      'humidity|30-70': 50,
      lastMaintenance: () => Mock.Random.datetime('yyyy-MM-dd'),
      nextMaintenance: () => Mock.Random.datetime('yyyy-MM-dd'),
      'totalChargingTime|1000-10000': 5000,
      'totalChargingCount|100-1000': 500,
      'totalEnergyOutput|1000-50000': 25000,
      // 实时状态
      realTimeData: {
        'outputVoltage|200-250': 230,
        'outputCurrent|0-30': 15,
        'outputPower|0-5000': 3450,
        'chargingTime|0-180': 45,
        'energyDelivered|0-50': 25,
        'chargingProgress|0-100': 65
      },
      errorCode: () => Mock.Random.boolean() ? `CS${Mock.Random.string('number', 3)}` : undefined,
      errorMessage: () => Mock.Random.boolean() ? Mock.Random.csentence(5, 15) : undefined,
      // 调度信息
      schedule: {
        'isScheduled|1': [true, false],
        scheduledAGV: () => Mock.Random.boolean() ? `AGV-${Mock.Random.string('number', 3)}` : undefined,
        scheduledTime: () => Mock.Random.boolean() ? Mock.Random.datetime('yyyy-MM-dd HH:mm:ss') : undefined,
        'priority|1': ['low', 'medium', 'high', 'urgent']
      }
    }]
  }).list.map((item: any) => ({
    ...item,
    id: `CS-${String(item.id).padStart(3, '0')}`
  }))
}

// 生成充电记录数据
const generateChargingRecords = (): ChargingRecord[] => {
  return Mock.mock({
    'list|20': [{
      'id|+1': 1,
      chargingStationId: () => `CS-${Mock.Random.string('number', 3)}`,
      agvId: () => `AGV-${Mock.Random.string('number', 3)}`,
      startTime: () => Mock.Random.datetime('yyyy-MM-dd HH:mm:ss'),
      endTime: () => Mock.Random.boolean() ? Mock.Random.datetime('yyyy-MM-dd HH:mm:ss') : undefined,
      'duration|30-180': 90,
      'startBattery|10-30': 20,
      'endBattery|80-100': 95,
      'energyDelivered|10-50': 30,
      'averagePower|2000-5000': 3500,
      'status|1': ['charging', 'completed', 'interrupted', 'failed'],
      'cost|10-100': 45
    }]
  }).list.map((item: any) => ({
    ...item,
    id: `CR-${String(item.id).padStart(6, '0')}`
  }))
}

// 生成充电调度任务数据
const generateChargingScheduleTasks = (): ChargingScheduleTask[] => {
  return Mock.mock({
    'list|15': [{
      'id|+1': 1,
      agvId: () => `AGV-${Mock.Random.string('number', 3)}`,
      chargingStationId: () => Mock.Random.boolean() ? `CS-${Mock.Random.string('number', 3)}` : undefined,
      'priority|1': ['low', 'medium', 'high', 'urgent'],
      requestTime: () => Mock.Random.datetime('yyyy-MM-dd HH:mm:ss'),
      scheduledTime: () => Mock.Random.boolean() ? Mock.Random.datetime('yyyy-MM-dd HH:mm:ss') : undefined,
      'estimatedDuration|30-120': 60,
      'currentBattery|10-40': 25,
      'targetBattery|80-100': 90,
      'status|1': ['pending', 'scheduled', 'charging', 'completed', 'cancelled'],
      'reason|1': ['低电量', '任务完成', '定时充电', '维护前充电']
    }]
  }).list.map((item: any) => ({
    ...item,
    id: `ST-${String(item.id).padStart(6, '0')}`
  }))
}

// 生成任务数据
const generateTasks = (): Task[] => {
  return Mock.mock({
    'list|20': [{
      'id|+1': 1,
      'type|1': ['transport', 'pickup', 'dropoff', 'charge'],
      'status|1': ['pending', 'assigned', 'executing', 'completed', 'failed'],
      'priority|1': ['low', 'medium', 'high', 'urgent'],
      agvId: () => Mock.Random.boolean() ? `AGV-${Mock.Random.string('number', 3)}` : undefined,
      fromLocation: () => `位置-${Mock.Random.string('upper', 2)}${Mock.Random.string('number', 2)}`,
      toLocation: () => `位置-${Mock.Random.string('upper', 2)}${Mock.Random.string('number', 2)}`,
      containerId: () => Mock.Random.boolean() ? `BOX-${Mock.Random.string('number', 6)}` : undefined,
      shelfId: () => Mock.Random.boolean() ? `SHELF-${Mock.Random.string('number', 4)}` : undefined,
      createTime: () => Mock.Random.datetime('yyyy-MM-dd HH:mm:ss'),
      startTime: () => Mock.Random.boolean() ? Mock.Random.datetime('yyyy-MM-dd HH:mm:ss') : undefined,
      endTime: () => Mock.Random.boolean() ? Mock.Random.datetime('yyyy-MM-dd HH:mm:ss') : undefined,
      'estimatedDuration|300-3600': 1800,
      'actualDuration|300-3600': 1800
    }]
  }).list.map((item: any) => ({
    ...item,
    id: `TASK-${String(item.id).padStart(6, '0')}`
  }))
}

// 生成料箱数据
const generateContainers = (): Container[] => {
  return Mock.mock({
    'list|30': [{
      'id|+1': 1,
      barcode: () => Mock.Random.string('number', 12),
      'type|1': ['标准箱', '大型箱', '小型箱', '特殊箱'],
      'status|1': ['empty', 'loaded', 'in_transit', 'stored'],
      'weight|0-50': 25,
      dimensions: {
        'length|300-600': 400,
        'width|200-400': 300,
        'height|150-300': 200
      },
      currentLocation: () => Mock.Random.boolean() ? `位置-${Mock.Random.string('upper', 2)}${Mock.Random.string('number', 2)}` : undefined,
      shelfId: () => Mock.Random.boolean() ? `SHELF-${Mock.Random.string('number', 4)}` : undefined,
      'contents|0-5': [{
        'id|+1': 1,
        name: () => Mock.Random.cword(2, 4),
        'quantity|1-100': 50,
        'unit|1': ['个', '件', 'kg', 'L'],
        batch: () => Mock.Random.boolean() ? Mock.Random.string('upper', 2) + Mock.Random.string('number', 6) : undefined
      }]
    }]
  }).list.map((item: any) => ({
    ...item,
    id: `BOX-${String(item.id).padStart(6, '0')}`
  }))
}

// 生成货架数据
const generateShelves = (): Shelf[] => {
  return Mock.mock({
    'list|15': [{
      'id|+1': 1,
      name: () => `货架-${Mock.Random.string('upper', 1)}${Mock.Random.string('number', 2)}`,
      'type|1': ['标准货架', '高位货架', '流利货架', '悬臂货架'],
      'status|1': ['available', 'occupied', 'maintenance'],
      'capacity|10-100': 50,
      'currentLoad|0-50': 25,
      position: {
        'x|1-1000': 500,
        'y|1-800': 400,
        'floor|1-3': 1
      },
      'containers|0-10': [() => `BOX-${Mock.Random.string('number', 6)}`]
    }]
  }).list.map((item: any) => ({
    ...item,
    id: `SHELF-${String(item.id).padStart(4, '0')}`
  }))
}

// 生成故障数据
const generateFaults = (): Fault[] => {
  return Mock.mock({
    'list|8': [{
      'id|+1': 1,
      'type|1': ['agv', 'charging', 'system', 'network'],
      'level|1': ['info', 'warning', 'error', 'critical'],
      'status|1': ['open', 'in_progress', 'resolved', 'closed'],
      agvId: () => Mock.Random.boolean() ? `AGV-${Mock.Random.string('number', 3)}` : undefined,
      chargingStationId: () => Mock.Random.boolean() ? `CS-${Mock.Random.string('number', 3)}` : undefined,
      title: () => Mock.Random.csentence(5, 10),
      description: () => Mock.Random.cparagraph(1, 3),
      createTime: () => Mock.Random.datetime('yyyy-MM-dd HH:mm:ss'),
      resolveTime: () => Mock.Random.boolean() ? Mock.Random.datetime('yyyy-MM-dd HH:mm:ss') : undefined,
      assignee: () => Mock.Random.boolean() ? Mock.Random.cname() : undefined
    }]
  }).list.map((item: any) => ({
    ...item,
    id: `FAULT-${String(item.id).padStart(6, '0')}`
  }))
}

// 生成仪表盘统计数据
const generateDashboardStats = (): DashboardStats => {
  return Mock.mock({
    agv: {
    total: 14,    // 10-20之间的随机数
    online: 11,   // 8-15之间的随机数
    working: 5,   // 3-8之间的随机数
    charging: 2,  // 1-3之间的随机数
    idle: 4       // 2-6之间的随机数
    },
    tasks: {
      'total|50-100': 75,
      'pending|5-15': 10,
      'executing|3-10': 6,
      'completed|30-60': 45,
      'failed|0-5': 2
    },
    charging: {
      'total|6-10': 8,
      'available|3-6': 4,
      'occupied|1-3': 2,
      'maintenance|0-2': 1
    },
    faults: {
      'total|5-15': 8,
      'open|2-8': 5,
      'critical|0-3': 1
    }
  })
}

// 生成用户数据
// nan_T 2026-09-24: 字段对齐 User 接口（id:number, roleid:number, isactive:string）
const generateUsers = (): User[] => {
  return [
    {
      id: 1,
      username: 'admin',
      roleid: 0,
      password: '',
      lastLogin: Mock.Random.datetime('yyyy-MM-dd HH:mm:ss'),
      isactive: '1'
    },
    {
      id: 2,
      username: 'operator',
      roleid: 1,
      password: '',
      lastLogin: Mock.Random.datetime('yyyy-MM-dd HH:mm:ss'),
      isactive: '1'
    },
    {
      id: 3,
      username: 'viewer',
      roleid: 2,
      password: '',
      lastLogin: Mock.Random.datetime('yyyy-MM-dd HH:mm:ss'),
      isactive: '1'
    }
  ]
}

// Mock API接口

// 认证API
Mock.mock('/api/auth/login', 'post', (options: any) => {
  const { username, password } = JSON.parse(options.body)
  console.log('登录请求:', { username, password })
  
  const users = generateUsers()
  const user = users.find(u => u.username === username)
  
  if (!user) {
    return {
      code: 401,
      message: '用户名不存在',
      data: null
    }
  }
  
  // 简单的密码验证
  const validPasswords: Record<string, string> = {
    admin: 'admin123',
    operator: 'op123',
    viewer: 'view123'
  }
  
  if (validPasswords[username] !== password) {
    return {
      code: 401,
      message: '密码错误',
      data: null
    }
  }
  
  // 生成token
  const token = `token_${username}_${Date.now()}`
  
  return {
    code: 200,
    message: '登录成功',
    data: {
      user: {
        ...user,
        lastLogin: new Date().toLocaleString()
      },
      token,
      expiresIn: 7200 // 2小时
    }
  }
})

Mock.mock('/api/auth/logout', 'post', {
  code: 200,
  message: '退出成功',
  data: null
})

Mock.mock('/api/auth/user', 'get', (options: any) => {
  const token = options.headers?.Authorization?.replace('Bearer ', '')
  
  if (!token || !token.startsWith('token_')) {
    return {
      code: 401,
      message: '未授权',
      data: null
    }
  }
  
  // 从token中提取用户名
  const username = token.split('_')[1]
  const users = generateUsers()
  const user = users.find(u => u.username === username)
  
  if (!user) {
    return {
      code: 401,
      message: '用户不存在',
      data: null
    }
  }
  
  return {
    code: 200,
    message: 'success',
    data: user
  }
})

Mock.mock('/api/auth/refresh', 'post', (options: any) => {
  const token = options.headers?.Authorization?.replace('Bearer ', '')
  
  if (!token || !token.startsWith('token_')) {
    return {
      code: 401,
      message: '无效的token',
      data: null
    }
  }
  
  // 生成新token
  const username = token.split('_')[1]
  const newToken = `token_${username}_${Date.now()}`
  
  return {
    code: 200,
    message: 'token刷新成功',
    data: {
      token: newToken,
      expiresIn: 7200
    }
  }
})

Mock.mock('/api/dashboard/stats', 'get', {
  code: 200,
  message: 'success',
  data: generateDashboardStats()
})

Mock.mock(/\/api\/agv\/list/, 'get', (options: any) => {
  console.log('AGV List API called with options:', options)
  // 解析查询参数
  const url = new URL(options.url, 'http://localhost')
  const page = parseInt(url.searchParams.get('page') || '1')
  const pageSize = parseInt(url.searchParams.get('pageSize') || '10')
  const status = url.searchParams.get('status')
  const keyword = url.searchParams.get('keyword')
  
  let agvs = generateAGVs()

  // nan_T 2026-09-24: mock AGV 数据结构为旧式（status/name 小写），用 as any 绕过 AGV 接口类型检查
  // 根据状态过滤
  if (status && status !== 'all') {
    agvs = agvs.filter((agv: any) => agv.status === status)
  }

  // 根据关键词过滤
  if (keyword) {
    agvs = agvs.filter((agv: any) =>
      String(agv.name || '').toLowerCase().includes(keyword.toLowerCase()) ||
      String(agv.id).toLowerCase().includes(keyword.toLowerCase())
    )
  }
  
  const total = agvs.length
  const start = (page - 1) * pageSize
  const end = start + pageSize
  const list = agvs.slice(start, end)
  
  return {
    code: 200,
    message: 'success',
    data: {
      list,
      total,
      page,
      pageSize
    }
  }
})

// AGV详情
Mock.mock(/\/api\/agv\/AGV-\d+$/, 'get', (options: any) => {
  const id = options.url.split('/').pop()
  const agvs = generateAGVs()
  const agv = agvs.find(item => item.id === id) || agvs[0]
  return {
    code: 200,
    message: 'success',
    data: agv
  }
})

// AGV实时状态
Mock.mock(/\/api\/agv\/AGV-\d+\/realtime$/, 'get', (options: any) => {
  const id = options.url.split('/')[3]
  return {
    code: 200,
    message: 'success',
    data: generateAGVRealTimeStatus(id)
  }
})

// AGV控制指令
Mock.mock(/\/api\/agv\/AGV-\d+\/control$/, 'post', {
  code: 200,
  message: 'success',
  data: null
})

// AGV命令发送
Mock.mock(/\/api\/agv\/AGV-\d+\/command$/, 'post', {
  code: 200,
  message: 'success',
  data: null
})

// AGV统计数据
Mock.mock(/\/api\/agv\/AGV-\d+\/statistics$/, 'get', {
  code: 200,
  message: 'success',
  data: {
    'daily|7': [{
      date: () => Mock.Random.date('yyyy-MM-dd'),
      'tasks|5-20': 12,
      'distance|50-200': 120,
      'runtime|6-10': 8
    }],
    'hourly|24': [{
      hour: '@integer(0, 23)',
      'tasks|0-3': 1,
      'distance|5-25': 15,
      'speed|20-40': 30
    }]
  }
})

// AGV路径
Mock.mock(/\/api\/agv\/AGV-\d+\/path$/, 'get', {
  code: 200,
  message: 'success',
  data: {
    'current|10-20': [{
      'x|1-1000': 500,
      'y|1-800': 400,
      'timestamp': () => Mock.Random.datetime('yyyy-MM-dd HH:mm:ss')
    }],
    'planned|5-15': [{
      'x|1-1000': 500,
      'y|1-800': 400,
      'action|1': ['move', 'pickup', 'dropoff', 'wait']
    }]
  }
})

// AGV维护日志
Mock.mock(/\/api\/agv\/AGV-\d+\/maintenance-log$/, 'get', {
  code: 200,
  message: 'success',
  data: {
    'list|5-10': [{
      'id|+1': 1,
      date: () => Mock.Random.datetime('yyyy-MM-dd'),
      'type|1': ['定期保养', '故障维修', '升级更新', '清洁保养'],
      'status|1': ['completed', 'scheduled', 'in_progress'],
      description: () => Mock.Random.csentence(10, 20),
      technician: () => Mock.Random.cname(),
      'duration|1-8': 4
    }]
  }
})

Mock.mock(/\/api\/charging\/list/, 'get', (options: any) =>   {
  console.log(options)
  return {
    code: 200,
    message: 'success',
    data: {
    list: generateChargingStations(),
    total: 8,
    page: 1,
    pageSize: 10
    }
  }
})

// 充电桩详情
Mock.mock(/\/api\/charging\/CS-\d+$/, 'get', (options: any) => {
  const id = options.url.split('/').pop()
  const stations = generateChargingStations()
  const station = stations.find(item => item.id === id) || stations[0]
  return {
    code: 200,
    message: 'success',
    data: station
  }
})

// 充电桩实时数据
Mock.mock(/\/api\/charging\/CS-\d+\/realtime$/, 'get', (options: any) => {
  const id = options.url.split('/')[3]
  return {
    code: 200,
    message: 'success',
    data: Mock.mock({
      id: id,
      timestamp: () => Mock.Random.datetime('yyyy-MM-dd HH:mm:ss'),
      'outputVoltage|200-250': 230,
      'outputCurrent|0-30': 15,
      'outputPower|0-5000': 3450,
      'chargingTime|0-180': 45,
      'energyDelivered|0-50': 25,
      'chargingProgress|0-100': 65,
      'temperature|20-45': 32,
      'humidity|30-70': 50,
      'efficiency|85-98': 92
    })
  }
})

// 充电桩统计数据
Mock.mock(/\/api\/charging\/CS-\d+\/statistics$/, 'get', {
  code: 200,
  message: 'success',
  data: {
    'daily|7': [{
      date: () => Mock.Random.date('yyyy-MM-dd'),
      'chargingCount|3-15': 8,
      'energyOutput|50-200': 120,
      'averageEfficiency|85-98': 92,
      'uptime|20-24': 23
    }],
    'hourly|24': [{
      hour: '@integer(0, 23)',
      'power|0-5000': 3000,
      'current|0-30': 15,
      'voltage|200-250': 230
    }]
  }
})

// 充电桩控制
Mock.mock(/\/api\/charging\/CS-\d+\/start$/, 'post', {
  code: 200,
  message: 'success',
  data: null
})

Mock.mock(/\/api\/charging\/CS-\d+\/stop$/, 'post', {
  code: 200,
  message: 'success',
  data: null
})

Mock.mock(/\/api\/charging\/CS-\d+\/emergency-stop$/, 'post', {
  code: 200,
  message: 'success',
  data: null
})

// 充电桩维护
Mock.mock(/\/api\/charging\/CS-\d+\/maintenance$/, 'post', {
  code: 200,
  message: 'success',
  data: null
})

Mock.mock(/\/api\/charging\/CS-\d+\/maintenance-log$/, 'get', {
  code: 200,
  message: 'success',
  data: {
    'list|5-10': [{
      'id|+1': 1,
      date: () => Mock.Random.datetime('yyyy-MM-dd'),
      'type|1': ['定期保养', '故障维修', '清洁维护', '部件更换'],
      'status|1': ['completed', 'scheduled', 'in_progress'],
      description: () => Mock.Random.csentence(10, 20),
      technician: () => Mock.Random.cname(),
      'duration|2-8': 4,
      'cost|500-3000': 1500
    }]
  }
})

// 充电记录
Mock.mock('/api/charging/records', 'get', {
  code: 200,
  message: 'success',
  data: {
    list: generateChargingRecords(),
    total: 20,
    page: 1,
    pageSize: 10
  }
})

Mock.mock(/\/api\/charging\/records\/CR-\d+$/, 'get', (options: any) => {
  const id = options.url.split('/').pop()
  const records = generateChargingRecords()
  const record = records.find(item => item.id === id) || records[0]
  return {
    code: 200,
    message: 'success',
    data: record
  }
})

// 充电调度
Mock.mock('/api/charging/schedule', 'get', {
  code: 200,
  message: 'success',
  data: {
    list: generateChargingScheduleTasks(),
    total: 15,
    page: 1,
    pageSize: 10
  }
})

Mock.mock('/api/charging/schedule', 'post', {
  code: 200,
  message: 'success',
  data: generateChargingScheduleTasks()[0]
})

Mock.mock(/\/api\/charging\/schedule\/ST-\d+$/, 'put', {
  code: 200,
  message: 'success',
  data: null
})

Mock.mock(/\/api\/charging\/schedule\/ST-\d+\/cancel$/, 'post', {
  code: 200,
  message: 'success',
  data: null
})

// 自动调度
Mock.mock('/api/charging/auto-schedule', 'post', {
  code: 200,
  message: 'success',
  data: {
    scheduledTasks: 3,
    message: '自动调度完成，已安排3个充电任务'
  }
})

Mock.mock(/\/api\/charging\/optimal-station\/AGV-\d+$/, 'get', (options: any) => {
  const agvId = options.url.split('/').pop()
  console.log('Getting optimal station for AGV:', agvId)
  const stations = generateChargingStations()
  const availableStations = stations.filter(s => s.status === 'available')
  const optimalStation = availableStations[0] || stations[0]
  return {
    code: 200,
    message: 'success',
    data: optimalStation
  }
})

Mock.mock(/\/api\/task\/list/, 'get', (params: any) => {
  console.log(params)
  return {
    code: 200,
    message: 'success',
    data: {
      list: generateTasks(),
      total: 20,
      page: 1,
      pageSize: 10
    }
  }
})

Mock.mock(/\/api\/container\/list/, 'get', (params: any) => {
  console.log(params)
  return {
    code: 200,
    message: 'success',
    data: {
      list: generateContainers(),
      total: 30,
      page: 1,
      pageSize: 10
    }
  }
})

Mock.mock(/\/api\/shelf\/list/, 'get', (params: any) => {
  console.log(params)
  return {
    code: 200,
    message: 'success',
    data: {
    list: generateShelves(),
    total: 15,
    page: 1,
    pageSize: 10
    }
  }
})

Mock.mock(/\/api\/fault\/list/, 'get', (params: any) => {
  console.log(params)
  return {
    code: 200,
    message: 'success',
    data: {
    list: generateFaults(),
      total: 8,
      page: 1,
      pageSize: 10
    }
  }
})

// 生成AGV实时状态数据
const generateAGVRealTimeStatus = (id: string): AGVRealTimeStatus => {
  return Mock.mock({
    id: id,
    timestamp: () => Mock.Random.datetime('yyyy-MM-dd HH:mm:ss'),
    position: {
      'x|1-1000': 500,
      'y|1-800': 400,
      'floor|1-3': 1,
      'angle|0-360': 180
    },
    'speed|0-50': 25,
    'battery|20-100': 80,
    'status|1': ['online', 'offline', 'charging', 'working', 'idle'],
    sensors: {
      'lidar|1': [true, false],
      'camera|1': [true, false],
      'ultrasonic|1': [true, false],
      'emergency|1': [true, false]
    },
    'temperature|20-45': 32,
    'signal|60-100': 85
  })
}

// 确认所有Mock API已配置完成
console.log('✅ 所有Mock API接口配置完成，共配置了以下接口:')
console.log('- /api/dashboard/stats')
console.log('- /api/agv/list')
console.log('- /api/agv/{id}')
console.log('- /api/agv/{id}/realtime')
console.log('- /api/agv/{id}/control')
console.log('- /api/agv/{id}/command')
console.log('- /api/agv/{id}/statistics')
console.log('- /api/agv/{id}/path')
console.log('- /api/agv/{id}/maintenance-log')
console.log('- /api/charging/list')
console.log('- /api/charging/{id}')
console.log('- /api/charging/{id}/realtime')
console.log('- /api/charging/{id}/statistics')
console.log('- /api/charging/{id}/start')
console.log('- /api/charging/{id}/stop')
console.log('- /api/charging/{id}/emergency-stop')
console.log('- /api/charging/{id}/maintenance')
console.log('- /api/charging/{id}/maintenance-log')
console.log('- /api/charging/records')
console.log('- /api/charging/schedule')
console.log('- /api/charging/auto-schedule')
console.log('- /api/charging/optimal-station/{agvId}')
console.log('- /api/task/list')
console.log('- /api/container/list')
console.log('- /api/shelf/list')
console.log('- /api/fault/list')

export default Mock 