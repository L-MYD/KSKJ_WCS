# WCS 提供给 WMS 的接口（牙叉机 / AGV 接驳）

| 项目 | 内容 |
| --- | --- |
| 系统 | 宁波项目 WCS |
| 版本 | V1.1 |
| 日期 | 2026-12-12 |
| 调用方向 | WMS → WCS |

本文档仅包含 WMS 调用 WCS 的两个接口：

| 序号 | 接口 | 用途 |
| --- | --- | --- |
| 1 | `/api/WCS/AgvUnload` | AGV 卸货完成后，WMS 上报已卸到牙叉机的托盘号 |
| 2 | `/api/WCS/GetForkliftHeight` | 查询牙叉机高度/状态 |

公共约定：

- `Content-Type: application/json`，UTF-8
- 字段名区分大小写，与本文档一致
- 响应统一用 `msgType` 表示业务结果：`S` 成功、`F` 业务失败、`E` 异常；失败原因见 `msgText`

---

## 一、AGV 卸货完成上报

### 1.1 基本信息

| 项 | 值 |
| --- | --- |
| 地址 | `{WCS地址}/api/WCS/AgvUnload` |
| 方法 | POST |
| Content-Type | application/json |
| 调用方 | WMS |
| 调用时机 | WMS 确认 AGV 卸货完成，且已创建二段入库任务之后 |

### 1.2 请求参数

| 字段 | 类型 | 必填 | 说明 |
| --- | --- | --- | --- |
| `WmsId` | string | 是 | WMS 二段入库任务号 |
| `WcsId` | string | 否 | WCS 流水号 |
| `StationCode` | string | 是 | 接驳口（WMS 站点名，如 `OUT04`） |
| `Palno` | string | 是 | 已卸到牙叉机上的托盘号 |

请求示例：

```json
{
  "WmsId": "WMS-SEG2-001",
  "WcsId": "WCS-0001",
  "StationCode": "OUT04",
  "Palno": "TP0001"
}
```

### 1.3 响应参数

| 字段 | 类型 | 说明 |
| --- | --- | --- |
| `msgType` | string | `S` 成功 / `F` 业务失败 / `E` 异常 |
| `msgText` | string | 结果描述 |
| `WmsId` | string | 原样带回请求的 `WmsId` |

成功示例：

```json
{ "msgType": "S", "msgText": "成功", "WmsId": "WMS-SEG2-001" }
```

### 1.4 失败情况

| HTTP | msgText | 原因 |
| --- | --- | --- |
| 400 | `请求体不能为空` | 请求体缺失 |
| 400 | `缺少 StationCode 字段` | 未传接驳口 |
| 400 | `缺少 Palno 字段` | 未传托盘号 |
| 500 | 异常信息 | 服务内部异常，需查 WCS 日志 |

说明：WCS 会把托盘号登记到对应接驳口，后续外检扫码时用于核对；若与外检扫码不一致，以扫码为准并记录告警日志。

调用成功后 WCS 会向 PLC 下发一条 `TO` 指令，把托盘从牙叉机送入输送线：

| `StationCode` | TO 目标 |
| --- | --- |
| `6001` | `6002` |
| `6004` | `6005` |

`StationCode` 不是 `6001`/`6004` 时不生成 TO 指令，仅记录告警日志。

---

## 二、查询牙叉机高度

### 2.1 基本信息

| 项 | 值 |
| --- | --- |
| 地址 | `{WCS地址}/api/WCS/GetForkliftHeight` |
| 方法 | POST |
| Content-Type | application/json |
| 调用方 | WMS |
| 调用时机 | WMS 允许 AGV 卸货前，确认牙叉机处于低位 |

### 2.2 请求参数

| 字段 | 类型 | 必填 | 说明 |
| --- | --- | --- | --- |
| `ForkliftCodes` | string[] | 否 | 牙叉机编号，支持 `6001`、`6004`；为空或 `{}` 返回全部 |

请求示例：

```json
{ "ForkliftCodes": ["6001", "6004"] }
```

### 2.3 响应参数

| 字段 | 类型 | 说明 |
| --- | --- | --- |
| `msgType` | string | `S` 成功 / `E` 异常 |
| `msgText` | string | 结果描述 |
| `data` | array | 牙叉机状态列表 |

`data` 元素：

| 字段 | 类型 | 说明 |
| --- | --- | --- |
| `ForkliftCode` | string | 牙叉机编号（`6001` / `6004`） |
| `IsHigh` | bool | 提升机高位 |
| `IsLow` | bool | 提升机低位；**为 true 才允许 AGV 卸货** |
| `CanPickup` | bool | 提升机可以取货 |
| `CanPlace` | bool | 提升机可以放货 |
| `Palno` | string | 牙叉机上的托盘码，空表示无托盘 |

成功示例：

```json
{
  "msgType": "S",
  "msgText": "成功",
  "data": [
    { "ForkliftCode": "6001", "IsHigh": false, "IsLow": true, "CanPickup": false, "CanPlace": false, "Palno": "" },
    { "ForkliftCode": "6004", "IsHigh": false, "IsLow": true, "CanPickup": true,  "CanPlace": false, "Palno": "TP0001" }
  ]
}
```

### 2.4 失败情况

| HTTP | msgText 示例 | 原因 |
| --- | --- | --- |
| 400 | `JSON解析错误: ...` | 请求体格式非法 |
| 500 | `不支持的牙叉机编号: 6002，仅支持 6001 / 6004` | 传了未定义的编号 |
| 500 | `PLC未配置（ConveInfo表为空），无法读取牙叉机状态` | WCS 未配置 PLC |
| 500 | `ConveInfo未配置DB6块号（牙叉机数据块，现场为102）` | 未配置牙叉机数据块号 |
| 500 | `PLC连接失败(x.x.x.x): ...` | PLC 网络不通 |

---

## 三、调用时序

1. WMS 调用 `GetForkliftHeight`，确认目标牙叉机 `IsLow=true`。
2. WMS 允许 AGV 卸货。
3. WMS 确认卸货完成，创建二段入库任务。
4. WMS 调用 `AgvUnload` 上报接驳口和托盘号。

---

## 四、注意事项

1. **低位判断**：必须确认 `IsLow=true` 才允许 AGV 卸货，避免压托。
2. **查询频率**：`GetForkliftHeight` 为实时读 PLC，单次调用最长约 10 秒，建议在卸货前查询一次，不要高频轮询。
3. **牙叉机数据块**：`conveinfo.DB6Num` 需配置为 `102`，修改后需重启 WCS。
4. **站点编码**：`AgvUnload.StationCode` 使用 WMS 站点名。
