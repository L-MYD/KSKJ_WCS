// AGV相关类型
export interface AGV {
  id: number
  AgvCode: string
  AGVName: string
  IPAddress: string
  Status:'online' | 'offline' | 'charging' | 'working' | 'idle' | 'error' | 'maintenance'
  BatteryLevel: number
  CurrentPosition: string
  CurrentTaskId: string
  IsActive: boolean
  Speed: number

}
export interface TesAgv {
  id: number
  pssncode: string                    // PS-SN编号（如：PS-001，必须唯一）
  psname: string                      // PS小车名称（如：潜伏小车-01）
  ipaddress: string                   // IP地址
  pstype: string                      // ps小车类型
  status: string                      // 运行状态：0-离线, 1-在线空闲, 2-工作中, 3-充电中, 4-故障, 5-维护中
  batterylevel: number                // 电池电量
  currentposition: string             // 当前位置
  currenttaskId: string               // 当前任务id
  isactive: string                    // 是否启用（0-禁用，1-启用）
}
export interface PS {
  id: number
  pssncode: string                    // PS-SN编号（如：PS-001，必须唯一）
  psname: string                      // PS小车名称（如：潜伏小车-01）
  ipaddress: string                   // IP地址
  pstype: string                      // ps小车类型
  status: string                      // 运行状态：0-离线, 1-在线空闲, 2-工作中, 3-充电中, 4-故障, 5-维护中
  batterylevel: number                // 电池电量
  currentposition: string             // 当前位置
  currenttaskId: string               // 当前任务id
  isactive: string                    // 是否启用（0-禁用，1-启用）
}
// export interface AGV {
//   id: string
//   name: string
//   status: 'online' | 'offline' | 'charging' | 'working' | 'idle' | 'error' | 'maintenance'
//   battery: number
//   // position: {
//   //   x: number
//   //   y: number
//   //   floor: number
//   //   angle?: number // 朝向角度
//   // }
//   currentTask?: string
//   speed: number
//   maxSpeed: number
//   acceleration: number
//   lastUpdate: string
//   // 新增监控字段
//   model: string // 型号
//   serialNumber: string // 序列号
//   // firmware: string // 固件版本
//   ip: string // IP地址
//   // signal: number // 信号强度 0-100
//   // temperature: number // 温度
//   // loadWeight: number // 当前载重
//   // maxLoadWeight: number // 最大载重
//   // totalDistance: number // 总行驶距离
//   // totalRunTime: number // 总运行时间
//   // errorCode?: string // 错误代码
//   errorMessage?: string // 错误信息
//   // 传感器数据
//   // sensors: {
//   //   lidar: boolean // 激光雷达状态
//   //   camera: boolean // 摄像头状态
//   //   ultrasonic: boolean // 超声波传感器状态
//   //   emergency: boolean // 急停按钮状态
//   // }
//   // 运行统计
//   statistics: {
//     tasksCompleted: number // 完成任务数
//     tasksToday: number // 今日任务数
//     averageSpeed: number // 平均速度
//     efficiency: number // 工作效率
//   }
//   // 维护信息
//   // maintenance: {
//   //   lastMaintenance: string // 上次维护时间
//   //   nextMaintenance: string // 下次维护时间
//   //   maintenanceLevel: 'good' | 'warning' | 'critical' // 维护状态
//   // }
// }

// AGV控制指令类型
export interface AGVControlCommand {
  agvId: string
  command: 'start' | 'stop' | 'pause' | 'resume' | 'charge' | 'reset' | 'emergency_stop' | 'goto' | 'rotate'
  params?: {
    x?: number
    y?: number
    floor?: number
    angle?: number
    speed?: number
  }
}

// AGV实时状态
export interface AGVRealTimeStatus {
  id: number
  timestamp: string
  // position: {
  //   x: number
  //   y: number
  //   floor: number
  //   angle: number
  // }
  speed: number
  battery: number
  status: string
  // sensors: {
  //   lidar: boolean
  //   camera: boolean
  //   ultrasonic: boolean
  //   emergency: boolean
  // }
  // temperature: number
  // signal: number
}
export interface PSRealTimeStatus {
  id: number
  timestamp: string
  // position: {
  //   x: number
  //   y: number
  //   floor: number
  //   angle: number
  // }
  
  battery: number
  status: string
  // sensors: {
  //   lidar: boolean
  //   camera: boolean
  //   ultrasonic: boolean
  //   emergency: boolean
  // }
  // temperature: number
  // signal: number
}
// 充电桩类型
export interface ChargingStation {
  id: string
  name: string
  status: 'available' | 'occupied' | 'maintenance' | 'error' | 'offline'
  agvId?: string
  power: number
  voltage: number
  current: number
  position: {
    x: number
    y: number
    floor: number
  }
  // 新增监控字段
  model: string // 型号
  serialNumber: string // 序列号
  firmware: string // 固件版本
  ip: string // IP地址
  maxPower: number // 最大功率
  efficiency: number // 充电效率
  temperature: number // 设备温度
  humidity: number // 湿度
  lastMaintenance: string // 上次维护时间
  nextMaintenance: string // 下次维护时间
  totalChargingTime: number // 总充电时间
  totalChargingCount: number // 总充电次数
  totalEnergyOutput: number // 总输出电量
  // 实时状态
  realTimeData: {
    outputVoltage: number // 输出电压
    outputCurrent: number // 输出电流
    outputPower: number // 输出功率
    chargingTime: number // 当前充电时间
    energyDelivered: number // 已输出电量
    chargingProgress: number // 充电进度
  }
  // 故障信息
  errorCode?: string
  errorMessage?: string
  // 调度信息
  schedule: {
    isScheduled: boolean // 是否已调度
    scheduledAGV?: string // 调度的AGV
    scheduledTime?: string // 调度时间
    priority: 'low' | 'medium' | 'high' | 'urgent' // 优先级
  }
}

// 充电记录类型
export interface ChargingRecord {
  id: string
  chargingStationId: string
  agvId: string
  startTime: string
  endTime?: string
  duration?: number // 充电时长(分钟)
  startBattery: number // 开始电量
  endBattery?: number // 结束电量
  energyDelivered: number // 输出电量(kWh)
  averagePower: number // 平均功率
  status: 'charging' | 'completed' | 'interrupted' | 'failed'
  cost?: number // 充电费用
}

// 充电调度任务类型
export interface ChargingScheduleTask {
  id: string
  agvId: string
  chargingStationId?: string
  priority: 'low' | 'medium' | 'high' | 'urgent'
  requestTime: string
  scheduledTime?: string
  estimatedDuration: number // 预计充电时长
  currentBattery: number
  targetBattery: number
  status: 'pending' | 'scheduled' | 'charging' | 'completed' | 'cancelled'
  reason?: string // 充电原因
}

// 地图类型
export interface MapPoint {
  id: string
  name: string
  type: 'normal' | 'charging' | 'pickup' | 'dropoff' | 'storage'
  x: number
  y: number
  floor: number
  connections: string[]
}

export interface MapFloor {
  id: string
  name: string
  level: number
  points: MapPoint[]
  paths: MapPath[]
}

export interface MapPath {
  id: string
  from: string
  to: string
  distance: number
  bidirectional: boolean
}

// 任务类型（与后端 TescorrespondsWms 完全对应）
export interface Task {
  id: number;                 // 自增主键
  TesTaskID: string;          // TES 任务ID
  WmsTaskID: string;          // WMS 任务ID
  WmsTaskType: string;        // 任务类型（入库任务/出库任务等）
  Podid: string;              // 容器号
  CurrentPosition: string;    // 起始位置
  TargetLocation: string;     // 目标位置
  Statu: string;              // 任务状态
  CreationTime: string;       // 创建时间
  CompletionTime: string;     // 完成时间
  Priority: number;           // ✅ 新增：优先级（数值，1~5，数字越小优先级越高）
  MoveStage?: string;         // NAN_T 2026-09-24: 跨地图移库阶段（TES出库|PLC输送|TES入库|完成），单地图移库为空
  ConveMessType?: string;     // NAN_T 2026-09-24: 输送线（PLC）指令类型（TO/IM/OM/CL 等），仅输送线任务使用
  WcsId?: string;             // NAN_T 2026-09-24: WCS 任务流水号
  SubTaskCount?: number;      // NAN_T 2026-09-24: 同一 WMS 任务号下的关联任务条数（合并查询时返回）
  // 可选：如果后端返回 WmsTaskID 等字段名不一致，可在此映射，但一般保持一致
}

export interface WmsTaskDis {
  wmsId: string
  wcsId: string
  palno: string
  fromLocation: string
  toLocation: string
  ifPicking: string   // '0' 或 '1'
  num: string         // 优先级（字符串形式数字）
  taskType: string    // '01' 或 '05'
}

// NAN_T 2026-09-24: WMS 上报记录（每一次 WCS → WMS 调用）
export interface WmsReportRecord {
  id: number
  WmsTaskID: string
  MessType: number
  MessTypeName: string
  ReasonCode: number
  FromLocation: string
  ToLocation: string
  LoadUnitId: string
  OperationName: string
  Category: string
  RequestJson: string
  ReportResult: string
  ResultDesc: string
  HttpStatusCode: number
  DurationMs: number
  CreateTime: string
}

// export interface Task {
//   id: string
//   type: 'transport' | 'pickup' | 'dropoff' | 'charge'
//   status: 'pending' | 'assigned' | 'executing' | 'completed' | 'failed'
//   priority: 'low' | 'medium' | 'high' | 'urgent'
//   agvId?: string
//   fromLocation: string
//   toLocation: string
//   containerId?: string
//   shelfId?: string
//   createTime: string
//   startTime?: string
//   endTime?: string
//   estimatedDuration: number
//   actualDuration?: number
// }

// 料箱类型
export interface Container {
  id: string
  barcode: string
  type: string
  status: 'empty' | 'loaded' | 'in_transit' | 'stored'
  weight: number
  dimensions: {
    length: number
    width: number
    height: number
  }
  currentLocation?: string
  shelfId?: string
  contents: ContainerItem[]
}

export interface ContainerItem {
  id: string
  name: string
  quantity: number
  unit: string
  batch?: string
}

// 货架类型
export interface Shelf {
  id: string
  name: string
  type: string
  status: 'available' | 'occupied' | 'maintenance'
  capacity: number
  currentLoad: number
  position: {
    x: number
    y: number
    floor: number
  }
  containers: string[]
}

// 故障类型
export interface Fault {
  id: string
  type: 'agv' | 'charging' | 'system' | 'network'
  level: 'info' | 'warning' | 'error' | 'critical'
  status: 'open' | 'in_progress' | 'resolved' | 'closed'
  agvId?: string
  chargingStationId?: string
  title: string
  description: string
  createTime: string
  resolveTime?: string
  assignee?: string
}

export interface log {
  id: number;
  userType: string;
  logType: string;
  level: string;
  message: string;
  module: string;
  operation: string;
  details: string;
  userId: string;
  ipAddress: string;
  createTime: string;
  isArchived: string;
}
export interface plc {
  id: number
  PLCCode: string
  PLCName:string
  IPAddress:string
  Port: string
  Model: string
  Rack: string
  Slot: string
  IsActive: 'online' | 'offline'
  LastHeartbeat: string
}
export interface plcInfo {
  LogID: number
  PLC_ID: string
  PLC_IP:string
  Direction:string
  MessageType: string
  MessageContent: string
  RawData: string
  MessageTimestamp: string
  ProcessedTime: string
  ResponseTime: number
  StatusCode: string
  ErrorCode: string
  ErrorMessage: string
  RetryCount: number
  IsAcknowledged: number
}
// API响应类型
export interface ApiResponse<T> {
  code: number
  message: string
  data: T
}

export interface PageData<T> {
  list: T[]
  total: number
  page: number
  pageSize: number
}

// 统计数据类型
export interface DashboardStats {
  agv: {
    total: number
    online: number
    working: number
    charging: number
    idle: number
    error:number
    maintenance:number
  }
  tasks: {
    total: number
    pending: number
    executing: number
    completed: number
    failed: number
  }
  ps: {
    total: number
    online: number
    working: number
    charging: number
    idle: number
    error:number
    maintenance:number
  }
  faults: {
    total: number
    open: number
    critical: number
  }
}

export interface Storagelocation {
  location: string       // TES点位
  originalcode: string   // TES巷道号
  wmsreference: string   // WMS货位地址
}

// 任务统计类型
export interface TaskStats {
  total: number            // 任务总数
  pending: number          // 待执行
  executing: number        // 执行中
  completed: number        // 已完成
  failed: number           // 失败
  inboundUnfinished: number  // NAN_T 2026-10-24: 未完成入库任务数
  outboundUnfinished: number // NAN_T 2026-10-24: 未完成出库任务数
}

// 认证相关类型
export interface User {
  id: number
  username: string
  roleid: number // 改为数字类型 (0, 1, 2)
  password: string
  lastLogin?: string
  isactive: string
}

export interface UpdateUserRequest {
  id: number;
  username?: string;
  rolename?: string;   // "0" | "1" | "2"
  isactive?: string;   // "1" | "0"
}

// 更新用户响应中的 data 结构
export interface UpdateUserResponse {
  user: User;  // 注意：后端返回的 user 对象包含 userrole(字符串) 和 isactive(字符串)，需在转换后赋值给 User 类型
}

export interface LoginRequest {
  username: string
  password: string
  remember?: boolean
}

export interface RegisterRequest {
  username: string
  password: string
  confirmPassword: string
  userrole: '管理员' | '操作员' | '观察员'
}

export interface LoginResponse {
  user: User
  token: string
  refreshToken?: string
  expiresIn: number
}

export interface AuthState {
  isAuthenticated: boolean
  user: User | null
  token: string | null
  permissions: string[]
} 

// 类型定义 - PLC指令类
export interface PlcCommand {
  DataGuid: string
  PLCIP: string
  MessType: string
  StUintID: string
  FromLocation: string
  ToLacation: string
  StUnitHeight: string
  StUnitWeight: string
  ReasonCode: string
  CanWrite: string
}

// 类型定义 - WMS上报指令类
// NAN_T 2026-09-23: 对齐后端 GZNQ_WCS Models.WMSModel.WmsResponseData 真实上报结构，用于异常情况补发状态给WMS
//   messType 取 Common.Enum.MessType（WCS->WMS 上报：10立库入库完成/11四向车出库完成/12立库出库完成/13立库移库完成/18申请空托盘/46设备模式）
//   reasonCode 取 Common.Enum.ReasonCode（0成功/1入库阻挡/2出库阻挡/3移库取货阻挡/4移库放货阻挡/5移库故障/6任务阻碍/7取托无托/8未知故障）
export interface WmsCommand {
  sender: string
  messType: number
  taskId: string
  fromLocation: string
  toLocation: string
  loadUnitId: string
  loadUnitInfo?: { priority: number; unitSize?: string } | null
  reasonCode: number
  creationTime?: string
}

// 类型定义 - 更新ConveVisu接口，添加Podid字段
export interface ConveVisu {
  DataGuid: string
  PLCIP: string
  IndexNum: number
  DeviceNum: string | null
  StateType: number
  Status: number
  Podid?: string  // 添加容器号字段
}

export interface AgvPalletStation {
  id: number
  PSStationCode: string
  AGVStationCode: string
  StationName: string
  StationStatu: number
  OccupyStatus: number
  Podid: string
}

export interface WrapperMachine {
  id: number
  name: string
  ip: string
  isConnected: boolean
  hasError: boolean
  allowEnter: boolean
  startWrapping: boolean
  requestOut: boolean
  confirmOut: boolean
  signals: Array<{ name: string, value: boolean }>
}