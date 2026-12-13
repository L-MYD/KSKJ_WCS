# 修改站点流向接口（SetStationStatus）

| 项目 | 内容 |
| --- | --- |
| 系统 | 宁波项目 WCS |
| 版本 | V1.1 |
| 日期 | 2026-12-13 |
| 调用方向 | WMS → WCS → TES |

## 一、基本信息

| 项 | 值 |
| --- | --- |
| 地址 | `{WCS地址}/api/WCS/SetStationStatus` |
| 方法 | POST |
| Content-Type | application/json |
| 调用方 | WMS |

## 二、请求参数

| 字段 | 类型 | 必填 | 说明 |
| --- | --- | --- | --- |
| `stationCode` | string | 是 | 站点编码，支持 WMS 站点名（如 `OUT04`）或 TES 站点编码（如 `TES-04`） |
| `status` | int | 是 | 目标流向：`11` 出库、`12` 入库、`1` 禁用 |
| `ignoreChangeFlowCmd` | int | 否 | 兼容 TES 协议字段；WCS 下发 TES 时固定按 `1` 处理 |

请求示例：

```json
{
  "stationCode": "OUT04",
  "status": 12,
  "ignoreChangeFlowCmd": 0
}
```

## 三、响应参数

响应统一使用 `WcsReturn`：

| 字段 | 类型 | 说明 |
| --- | --- | --- |
| `msgType` | string | `S` 成功、`F` 业务失败、`E` 系统异常 |
| `msgText` | string | 结果描述 |
| `WmsId` | string | WMS 流水号；本接口请求不带该字段，固定返回 `null` |

### 3.1 成功

HTTP 200：

```json
{
  "msgType": "S",
  "msgText": "成功",
  "WmsId": null
}
```

### 3.2 失败

HTTP 400：

```json
{
  "msgType": "F",
  "msgText": "站点OUT04当前状态为占用，存在在途任务，请先完成任务或释放后再切换流向",
  "WmsId": null
}
```

| 场景 | HTTP | msgType | msgText |
| --- | --- | --- | --- |
| 请求体为空 | 400 | `F` | `请求体不能为空` |
| 缺少站点编码 | 400 | `F` | `缺少 stationCode 字段` |
| 缺少流向 | 400 | `F` | `缺少 status 字段` |
| 请求体格式错误 | 400 | `F` | `JSON解析错误: ...` |
| 流向取值非法 | 400 | `F` | `status 取值错误：11 出库、12 入库、1 禁用` |
| 站点有在途任务 | 400 | `F` | `站点XX当前状态为预占/占用，存在在途任务，请先完成任务或释放后再切换流向` |
| TES 返回失败 | 400 | `F` | TES 返回的业务提示或网络异常信息 |
| WCS 内部异常 | 500 | `E` | `系统错误: ...` |

## 四、处理逻辑

1. **站点编码映射**：WMS 站点名 → TES 站点编码，优先级为
   `stationname.TesStationName` → `stationstatus.StationCode` → 请求原值透传。
2. **在途任务保护**：站点当前状态为「预占」或「占用」时直接返回失败，不调用 TES，避免覆盖拣选口派单/释放依赖的状态。
3. **调用 TES**：`POST /tes/apiv2/setStationStatus`。
4. **同步本地流向**：TES 成功后更新本地 `stationstatus.status`
   （`11` → 出库、`12` → 入库、`1` → 禁用），与流向查询、外检入库判断保持一致。
5. **失败不改动**：TES 失败或校验不通过时，本地流向保持不变。
6. **日志**：每次调用（含 TES 请求/响应、成功/失败）均写入 WCS 日志表，便于追溯。

## 五、注意事项

1. `stationCode` 建议传 WMS 站点名，避免 TES 编码与本地字典不一致。
2. 切换成功后该站点在 WCS 的 `GetStationFlow` 查询结果会同步变化。
3. 站点有在途任务时需先执行完任务或调用 `StationRelease` 释放，再切换流向。
4. 入库方向（`status=12`）是外检入库的前置条件：WCS 外检按「站点流向=入库」查找入库站点，未切换会导致外检失败并触发入库回退通知。
