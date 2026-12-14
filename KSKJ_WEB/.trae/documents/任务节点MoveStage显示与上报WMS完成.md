# 任务节点 MoveStage 显示 + 每个节点上报 WMS 完成

## Context（背景与目标）

**需求**：前后端一起修改每个任务节点存储记录显示，每个节点可以直接上报 WMS 完成。

**当前问题**：

* 后端已有 4 个 WMS 完成上报方法（入库/穿梭车出库/出库/移库），但只在自动流程（TES 回调、PLC 到站）中触发，**没有手动触发入口**。

* 前端 TaskMonitoring.vue 表格**未显示 MoveStage（跨地图移库阶段）列**，用户看不到任务节点信息。

* 任务行操作列只有"详情/重试/取消"，**没有"上报WMS完成"按钮**，无法手动补发 WMS 完成状态。

**目标**：

1. 后端新增接口：接收任务 id → 查 TescorrespondsWms → 按 WmsTaskType 调对应 Report\*CompleteAsync → 成功后更新本地 Statu
2. 前端表格新增 MoveStage 列 + "上报WMS完成"按钮

## 实现方案

### 一、后端（d:\工作\GZNQ\_WCS）

#### 1. DataMonitoringService.cs — 新增 `ReportTaskWmsCompleteAsync(int id)`

**文件**：`d:\工作\GZNQ_WCS\Services\DataMonitoringService.cs`

该 Service 已注入 `WMSHttpServices _wmsService`（L28/L34/L39），直接复用。

**新增方法逻辑**（参考 `ToTesApiService.cs` L161-211 和 `PLCService.cs` L643-675 的自动上报实现）：

1. `TaskIdMapper.QueryDataAsync(id)` 查询任务记录 → 若 null 返回失败
2. 若 `Statu` 已是 "任务完成"，返回"已上报过"提示（防重复）
3. 按 `WmsTaskType` 字符串映射 MessType 枚举值：

   * `"入库任务"` → `MessType.InboundComplete=10` → `ReportInboundCompleteAsync`

   * `"出库任务"` → `MessType.OutboundComplete=12` → `ReportOutboundCompleteAsync`

   * `"移库任务"` → `MessType.MoveComplete=13` → `ReportMoveCompleteAsync`
4. 构造 `WmsResponseData`：

   * `Sender = "WCS"`

   * `MessType` = 映射值

   * `TaskId = trw.WmsTaskID`

   * `FromLocation = trw.CurrentPosition`

   * `ToLocation = trw.WMSTargetLocation ?? trw.TargetLocation`

   * `LoadUnitId = trw.Podid`

   * `ReasonCode = (int)ReasonCode.Success`（0）

   * `CreationTime = DateTime.Now`
5. 调用对应 `Report*CompleteAsync(taskmodel)`，判断 `response.Result == "succe"`
6. 成功后 `TaskIdMapper.UpdateStatusAsync` 更新本地：`Statu = "任务完成"`、`CompletionTime = now`、保留 `TesTaskID/TargetLocation/WcsId`
7. 返回包含成功/失败 + WMS 响应 Desc 的结构

#### 2. DataMonitoringController.cs — 新增接口

**文件**：`d:\工作\GZNQ_WCS\GZNQ_WCS\Controllers\DataMonitoringController.cs`

在 `GetTasklistAll`（L70-78）附近新增：

```
[HttpPost("task/report-wms-complete")]
public async Task<ApiResponse<object>> ReportTaskWmsComplete([FromQuery] int id)
{
    var result = await _dataMonitoringService.ReportTaskWmsCompleteAsync(id);
    return ApiResponse<object>.Success(result);
}
```

### 二、前端（d:\工作\GZNQ\_WEB\GZNQ\_WEB）

#### 1. types/index.ts — Task 接口新增 MoveStage

**文件**：`src\types\index.ts` L254-267

在 `Priority` 字段后新增：

```ts
MoveStage?: string;         // 跨地图移库阶段（TES出库|PLC输送|TES入库|完成），单地图移库为空
```

#### 2. api/index.ts — taskApi 新增 reportWmsComplete

**文件**：`src\api\index.ts` L341（forceUpdateTaskStatus 后）

```ts
// 手动上报 WMS 任务完成（按 WmsTaskType 自动路由入库/出库/移库完成上报）
reportWmsComplete: (id: number): Promise<ApiResponse<any>> => {
  return api.post('/Data/task/report-wms-complete', null, { params: { id } })
},
```

#### 3. TaskMonitoring.vue — 表格新增 MoveStage 列 + 上报按钮

**文件**：`src\views\Task\components\TaskMonitoring.vue`

**a) allColumns 数组新增 MoveStage**（L789 附近）：

```ts
{ key: 'MoveStage', title: '任务节点' },
```

**b) visibleColumns 默认值新增 'MoveStage'**（L792）：

```ts
const visibleColumns = ref(['TesTaskID', 'WmsTaskID', 'WmsTaskType', 'Statu', 'Priority', 'Podid', 'CurrentPosition', 'TargetLocation', 'MoveStage', 'CreationTime'])
```

**c) 新增 MoveStage 列**（在 TargetLocation 列后，L381 附近）：

```html
<el-table-column 
  v-if="visibleColumns.includes('MoveStage')"
  prop="MoveStage" 
  label="任务节点" 
  width="140"
>
  <template #default="{ row }">
    <el-tag v-if="row.MoveStage" size="small" type="info">{{ row.MoveStage }}</el-tag>
    <span v-else>-</span>
  </template>
</el-table-column>
```

**d) 操作列新增"上报WMS完成"按钮**（L426 取消按钮后）：

```html
<el-button 
  type="text" 
  size="small" 
  @click="handleReportWmsComplete(row)" 
  v-if="row.Statu !== '任务完成'"
  :loading="reportWmsLoading[row.id]"
>
  上报WMS完成
</el-button>
```

**e) 脚本新增**（参考 handleForceComplete L1316-1338 模式）：

* 新增 `const reportWmsLoading = ref<Record<number, boolean>>({})`

* 新增 `handleReportWmsComplete` 方法：

  1. `ElMessageBox.confirm` 二次确认
  2. 设置 `reportWmsLoading[row.id] = true`
  3. 调用 `taskApi.reportWmsComplete(row.id)`
  4. 成功 → `ElMessage.success` + `loadData()` 刷新
  5. 失败 → `ElMessage.error` 显示后端返回的错误信息
  6. finally → `reportWmsLoading[row.id] = false`

#### 4. TaskHistory.vue — 同步新增 MoveStage 列（可选）

**文件**：`src\views\Task\components\TaskHistory.vue`

历史任务表格也展示 TescorrespondsWms 数据，同步新增 MoveStage 列保持一致。仅新增列展示，历史记录不需要"上报WMS完成"按钮（已完成任务无需再上报）。

## 复用的现有代码

| 用途                          | 文件路径                                                | 方法/字段                                                            |
| --------------------------- | --------------------------------------------------- | ---------------------------------------------------------------- |
| 按主键查任务                      | `Helper\Mapper\TaskIdMapper.cs` L73-78              | `QueryDataAsync(int id)`                                         |
| 更新任务状态                      | `Helper\Mapper\TaskIdMapper.cs`                     | `UpdateStatusAsync(TescorrespondsWms)`                           |
| 入库完成上报                      | `Services\HttpServices\WMSHttpServices.cs` L135-138 | `ReportInboundCompleteAsync(WmsResponseData)`                    |
| 出库完成上报                      | `Services\HttpServices\WMSHttpServices.cs` L163-166 | `ReportOutboundCompleteAsync(WmsResponseData)`                   |
| 移库完成上报                      | `Services\HttpServices\WMSHttpServices.cs` L177-180 | `ReportMoveCompleteAsync(WmsResponseData)`                       |
| MessType 枚举                 | `Common\Enum\MessType.cs` L30/34/36                 | `InboundComplete=10` / `OutboundComplete=12` / `MoveComplete=13` |
| WmsTaskType 映射参考            | `Services\ToTesApiService.cs` L164-175              | switch(WmsTaskType) 设置 MessType                                  |
| WmsResponseData 构造参考        | `Services\PLCService.cs` L643-675                   | 手动构造 + 调用 + 更新本地状态                                               |
| 前端按钮+API调用模式                | `TaskMonitoring.vue` L1316-1338                     | `handleForceComplete` 模式                                         |
| Service 已注入 WMSHttpServices | `DataMonitoringService.cs` L28/L34/L39              | `_wmsService` 字段                                                 |

## 验证方式

1. **后端编译**：`dotnet build`（在 d:\工作\GZNQ\_WCS 目录）
2. **前端类型检查**：`npx vue-tsc --noEmit`（在 d:\工作\GZNQ\_WEB\GZNQ\_WEB 目录）应零报错
3. **运行时验证**：

   * 后端服务已在运行（192.168.3.26:5228），修改后会自动重载

   * 前端 dev server 已在运行（192.168.3.26:5173），HMR 自动生效

   * 浏览器登录 admin/123456 → 任务监控页面

   * 确认表格出现"任务节点"列

   * 选一个非"任务完成"状态的任务行 → 点击"上报WMS完成" → 确认弹窗 → 观察提示

   * 查看后端日志确认 Report\*CompleteAsync 被调用

