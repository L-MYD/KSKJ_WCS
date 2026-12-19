using WCS_Common.Helper;
using WCS_Helper;
using WCS_Helper.Mapper;
using WCS_Models.SqlModel;
using WCS_Models.TESModel;
using WCS_Models.WCSModel;
using WCS_Models.WMSModel;

namespace WCS_Services
{
    /// <summary>四个拣选站点：派单时预占，TES完成时占用，回库完成时释放。</summary>
    public static class SortingStationService
    {
        public const string PickingTaskType = "拣选出库任务";
        /// <summary>nan_T 2026-12-13：TES 侧只有 4 个拣选口和 2 个等待位，最多同时下发 6 个拣选任务。</summary>
        public const int MaxPickingTasks = 6;
        private static readonly string[] StationNames = { "OUT04", "OUT05", "OUT06", "OUT07" };
        // 串行处理判重、选站、落库和派单，避免并发收到同一 WmsId 时创建多条 TES 任务。
        private static readonly object DispatchLock = new object();
        private static readonly object StateLock = new object();
        private static int nextStation;

        /// <summary>WMS 同时传 SORTING_OUT 和 IfPicking=1 时，由 WCS 分配拣选站点。</summary>
        public static bool IsPicking(WMSTaskDisModel model) =>
            model?.ToLocation == "SORTING_OUT" && model.IfPicking == "1";

        public static bool IsWmsStation(string name) => StationNames.Contains(name);

        public static StationNameModel FindStation(string code) => string.IsNullOrWhiteSpace(code) ? null
            : StationNameModelCollection.DataList.SingleOrDefault(s => IsWmsStation(s.WmsStationName)
                && (s.WmsStationName == code || s.TesStationName == code));

        /// <summary>接管拣选出库、目标为拣选站的紧急出库，以及从拣选站出发的回库。</summary>
        public static bool Handles(WMSTaskDisModel model) => model != null &&
            (model.ToLocation == "SORTING_OUT"
                || (model.TaskType == "04" && (IsWmsStation(model.ToLocation) || FindStation(model.ToLocation) != null))
                || (model.TaskType == "03" && (IsWmsStation(model.FromLocation) || FindStation(model.FromLocation) != null)));

        public static bool IsManagedTask(TescorrespondsWms task) => task != null &&
            (task.WmsTaskType == PickingTaskType
                || (task.WmsTaskType == "紧急出库任务" && FindStation(task.TargetLocation) != null)
                || (task.WmsTaskType == "回库任务" && FindStation(task.CurrentPosition) != null));

        /// <summary>按固定顺序优先选择空闲站点，无空闲站点时轮询已占用站点。</summary>
        private static StationNameModel SelectStation()
        {
            var statuses = TaskDbContext.GetSortingStationStatuses(StationNames);
            var candidates = StationNames.Select(name =>
            {
                var mapping = StationNameModelCollection.DataList.SingleOrDefault(s => s.WmsStationName == name);
                var status = statuses.SingleOrDefault(s => s.WmsStationName == name);
                if (mapping == null || string.IsNullOrWhiteSpace(mapping.TesStationName)
                    || status == null || status.StationCode != mapping.TesStationName)
                    throw new InvalidOperationException($"{name}的StationName与stationstatus映射缺失或不一致");
                return (mapping, status);
            }).ToArray();
            if (candidates.Select(c => c.mapping.TesStationName).Distinct().Count() != StationNames.Length)
                throw new InvalidOperationException("OUT04～OUT07必须映射到四个不同的TES站点");

            // 每次从 OUT04 开始查找空闲站点，回库释放后即可重新获得优先权。
            for (int index = 0; index < candidates.Length; index++)
            {
                if (candidates[index].status.IsEmergencyOutbound == true || !IsFree(candidates[index].status.Status)) continue;
                nextStation = (index + 1) % candidates.Length;
                return candidates[index].mapping;
            }

            // 没有空闲站点时，从上次分配的下一站开始轮询占用站点，交给 TES 排队。
            for (int offset = 0; offset < candidates.Length; offset++)
            {
                int index = (nextStation + offset) % candidates.Length;
                if (candidates[index].status.IsEmergencyOutbound == true) continue;
                if (candidates[index].status.Status != "占用" && candidates[index].status.Status != "预占") continue;
                nextStation = (index + 1) % candidates.Length;
                return candidates[index].mapping;
            }
            throw new InvalidOperationException("无可用拣选站点：OUT04～OUT07均为紧急出库口或未启用出库");
        }

        /// <summary>WMS 每次提交完整名单，空数组解除全部紧急模式；与选站派单串行处理。</summary>
        public static EmergencyStationReturn SetEmergencyStations(List<string> stationCodes)
        {
            if (stationCodes == null || stationCodes.Any(string.IsNullOrWhiteSpace))
                return new EmergencyStationReturn { msgType = "F", msgText = "请求体必须为站点名数组，解除全部请传[]，数组项不能为空" };
            var names = stationCodes.Select(name => name.Trim()).Distinct().ToArray();
            if (names.Any(name => !IsWmsStation(name)))
                return new EmergencyStationReturn { msgType = "F", msgText = "仅支持WMS站点名OUT04、OUT05、OUT06、OUT07，整组未修改" };
            lock (DispatchLock)
            {
                try
                {
                    // 配置错误时整组拒绝，不能标记错误的物理站点。
                    var mappings = StationNames.Select(name => FindStation(name)).ToArray();
                    if (mappings.Any(mapping => string.IsNullOrWhiteSpace(mapping?.TesStationName))
                        || mappings.Select(mapping => mapping.TesStationName).Distinct().Count() != StationNames.Length)
                        throw new InvalidOperationException("OUT04～OUT07的StationName映射缺失或重复");
                    lock (StateLock)
                    {
                        var statuses = TaskDbContext.GetSortingStationStatuses(StationNames);
                        if (mappings.Any(mapping => statuses.SingleOrDefault(s => s.WmsStationName == mapping.WmsStationName)
                            ?.StationCode != mapping.TesStationName))
                            throw new InvalidOperationException("OUT04～OUT07的StationName与stationstatus映射不一致");
                        var saved = TaskDbContext.SaveEmergencyStations(StationNames, names);
                        foreach (var cached in StationstatusCollection.DataList)
                        {
                            var station = saved.SingleOrDefault(s => s.StationCode == cached.StationCode);
                            if (station != null) cached.IsEmergencyOutbound = station.IsEmergencyOutbound;
                        }
                        var current = StationNames.Where(name => names.Contains(name)).ToList();
                        LogHelper.Api(nameof(SetEmergencyStations), $"紧急出库站点完整名单已保存: [{string.Join(",", current)}]；已下发任务继续执行");
                        return new EmergencyStationReturn { msgType = "S", msgText = "成功", StationCodes = current };
                    }
                }
                catch (Exception ex)
                {
                    return new EmergencyStationReturn { msgType = "E", msgText = ex.Message };
                }
            }
        }

        // 已部署的站点可能仍保存旧的“出库”值，读到时按空闲处理。
        private static bool IsFree(string status) => status == "空闲" || status == "出库";

        private static string ResolveSource(string code)
        {
            var station = StationNameModelCollection.DataList.FirstOrDefault(s => s.WmsStationName == code);
            if (station != null) return station.TesStationName;
            return StoragelocationCollection.DataList.FirstOrDefault(s => s.Wmsreference == code)?.Location ?? code;
        }

        /// <summary>保存 WMS 任务及映射后的起终点，TES 确认后回填任务号。</summary>
        public static WcsReturn CreateTask(WMSTaskDisModel model)
        {
            lock (DispatchLock)
            {
                try
                {
                    if (string.IsNullOrWhiteSpace(model.WmsId) || string.IsNullOrWhiteSpace(model.Palno)
                        || string.IsNullOrWhiteSpace(model.FromLocation))
                        throw new ArgumentException("拣选站点任务缺少WmsId、Palno或FromLocation");
                    bool picking = IsPicking(model);
                    if (model.ToLocation == "SORTING_OUT" && !picking)
                        throw new ArgumentException("SORTING_OUT必须同时传IfPicking=1");

                    bool returning = !picking && model.TaskType == "03";
                    string type = picking ? PickingTaskType : returning ? "回库任务" : "紧急出库任务";
                    string source = ResolveSource(model.FromLocation);
                    if (returning && (FindStation(model.FromLocation) == null
                        || string.IsNullOrWhiteSpace(FindStation(model.FromLocation).TesStationName)))
                        throw new InvalidOperationException($"回库起点{model.FromLocation}缺少有效TES站点映射");
                    // 同一个 WmsId 沿用已落库的任务。参数一致时根据 TES 任务号返回 S 或 E，参数冲突返回 F。
                    var existing = TaskDbContext.GetSortingTaskByWmsId(model.WmsId);
                    if (existing != null)
                    {
                        bool same = existing.Podid == model.Palno && existing.CurrentPosition == source
                            && existing.WmsTaskType == type;
                        if (!picking)
                        {
                            string requestedTarget = returning ? ResolveReturnTarget(model.ToLocation) : FindStation(model.ToLocation)?.TesStationName;
                            same = same && existing.TargetLocation == requestedTarget;
                        }
                        if (!same) return Result(model, "F", "相同WmsId对应的托盘、起点、任务类型或目标不一致");
                        return string.IsNullOrWhiteSpace(existing.TesTaskID)
                            ? Result(model, "E", "任务已落库但TES创建结果待核对，不重复派单")
                            : Result(model, "S", "成功");
                    }

                    // nan_T 2026-12-13：只有终点是拣选口的任务（拣选出库、下发到拣选口的紧急出库）才受
                    // TES 同时承载上限（4 个拣选口 + 2 个等待位）限制；回库等其它任务不限制。
                    // 拣选出库的终点由 WCS 选口，一定落在拣选口；紧急出库按 WMS 指定站点判断。
                    bool toPickingPort = !returning && (picking || FindStation(model.ToLocation) != null);
                    if (toPickingPort)
                    {
                        if (TaskDbContext.GetSortingPendingTask(model.WmsId) != null)
                        {
                            LogHelper.Api(nameof(CreateTask), $"终点为拣选口的任务已在待下发队列，跳过重复入队: WmsId={model.WmsId}, 托盘={model.Palno}");
                            return Result(model, "S", "任务已在待下发队列，等待空位后自动下发");
                        }
                        int activePicking = CountActivePickingPortTasks();
                        if (activePicking >= MaxPickingTasks)
                        {
                            int pendingId = TaskDbContext.InsertSortingPendingTask(new SortingPendingTask
                            {
                                WmsId = model.WmsId,
                                Palno = model.Palno,
                                FromLocation = model.FromLocation,
                                ToLocation = model.ToLocation,
                                IfPicking = model.IfPicking,
                                Num = model.Num,
                                TaskType = model.TaskType,
                                CreationTime = DateTimeHelper.CnNow
                            });
                            if (pendingId <= 0)
                                throw new InvalidOperationException("任务加入拣选口待下发队列失败，未向TES派单");
                            LogHelper.Api(nameof(CreateTask),
                                $"终点为拣选口的任务已达TES上限{MaxPickingTasks}个（在途{activePicking}个），转待下发队列: " +
                                $"WmsId={model.WmsId}, 托盘={model.Palno}, 任务类型={type}, 队列记录={pendingId}");
                            return Result(model, "S", "任务已受理，终点为拣选口且已达上限，已加入待下发队列");
                        }
                    }

                    // 紧急出库使用 WMS 指定的站点，回库的目标由通道或货位字典转换。
                    var targetStation = returning ? null : picking ? SelectStation() : FindStation(model.ToLocation);
                    string target = returning ? ResolveReturnTarget(model.ToLocation) : targetStation?.TesStationName;
                    if (string.IsNullOrWhiteSpace(source) || string.IsNullOrWhiteSpace(target))
                        throw new InvalidOperationException("拣选站点任务的TES起点或目标映射为空");
                    string stationStatus = null;
                    if (targetStation != null)
                    {
                        var status = TaskDbContext.GetSortingStationStatuses(StationNames)
                            .SingleOrDefault(s => s.WmsStationName == targetStation.WmsStationName);
                        if (status == null || status.StationCode != target ||
                            (!IsFree(status.Status) && status.Status != "占用" && status.Status != "预占"))
                            throw new InvalidOperationException($"{targetStation.WmsStationName}未配置为有效出库站点");
                        stationStatus = status.Status;
                    }

                    // 先保存 WCS 任务，拿到 TES 成功响应后再回填 TES 任务号。
                    var task = new TescorrespondsWms
                    {
                        WcsId = "WCS" + Guid.NewGuid().ToString("N"), WmsTaskID = model.WmsId,
                        TesTaskID = "", WmsTaskType = type, CurrentPosition = source,
                        TargetLocation = target, Podid = model.Palno,
                        Statu = "任务创建中", CreationTime = DateTimeHelper.CnNow
                    };
                    if (targetStation != null)
                    {
                        lock (StateLock)
                        {
                            var saved = TaskDbContext.SaveSortingTaskWithReservation(task, target, stationStatus);
                            foreach (var cached in StationstatusCollection.DataList.Where(s => s.StationCode == target))
                                cached.Status = saved.Status;
                            stationStatus = saved.Status;
                        }
                    }
                    else if (TaskDbContext.InsertDataAsync(task) <= 0)
                        throw new InvalidOperationException("任务落库失败，未向TES派单");

                    // 先记录选站结果，TES 拒绝派单时也能对照 WMS 地址和实际发送的 TES 地址。
                    LogHelper.Api(nameof(CreateTask),
                        $"拣选站点任务已落库: 类型={type}, WmsId={task.WmsTaskID}, WcsId={task.WcsId}, 托盘={task.Podid}, " +
                        $"WMS起点={model.FromLocation}, TES起点={source}, WMS请求目标={model.ToLocation}, " +
                        $"WMS实际目标={targetStation?.WmsStationName ?? model.ToLocation}, TES目标={target}, 目标站点状态={stationStatus ?? "不适用"}");

                    // 回通道时保留托盘，等 WMS 返回具体货位后再执行下一段。
                    bool aisleTarget = returning && AislesCollection.DataList.Any(a => a.AislesName == target);
                    // 沿用普通搬运的 TES 请求号。创建结果待核对时保留原任务，避免后台重发造成重复搬运。
                    var response = ToTesApiService.CreateMoveTask(new newMoveTaskModel
                    {
                        wmsId = task.WmsTaskID, podId = task.Podid, currentPosition = source,
                        desPosition = target, wmsTaskMessType = model.TaskType,
                        priority = int.TryParse(model.Num, out int priority) ? priority : 3
                    }, new DesExt { Unload = aisleTarget ? 0 : 1 },
                        new TaskExt { AutoToRest = aisleTarget ? 0 : 1 },
                        enqueueOnFailure: false);
                    if (response == null || response.returnCode != 0 || response.data == null || response.data.taskID <= 0)
                    {
                        task.Statu = "派单结果待核对";
                        TaskDbContext.UpdateSortingTaskState(task);
                        return Result(model, "E", $"TES任务未确认创建成功，请核对已落库任务：{response?.returnMsg} {response?.returnUserMsg}");
                    }

                    task.TesTaskID = response.data.taskID.ToString(); task.Statu = "待执行";
                    if (TaskDbContext.UpdateStatusAsync(task) <= 0)
                        throw new InvalidOperationException($"TES任务{task.TesTaskID}已创建，保存关联失败，请核对，不要重复派单");
                    LogHelper.Api("SortingStation", $"任务已下发，站点状态={stationStatus ?? "不适用"}：WmsId={task.WmsTaskID}, TES任务={task.TesTaskID}, 目标={targetStation?.WmsStationName ?? model.ToLocation}, TES目标={target}");
                    return Result(model, "S", "成功");
                }
                catch (Exception ex) { return Result(model, "E", ex.Message); }
            }
        }

        /// <summary>nan_T 2026-12-13：4 个拣选口对应的 TES 站点，用于统计终点为拣选口的在途任务。</summary>
        private static List<string> PickingPortTesStations()
        {
            return StationNames
                .Select(name => FindStation(name)?.TesStationName)
                .Where(code => !string.IsNullOrWhiteSpace(code))
                .Distinct()
                .ToList();
        }

        /// <summary>nan_T 2026-12-13：终点为拣选口、仍在 TES 在途的任务数。</summary>
        private static int CountActivePickingPortTasks()
        {
            return TaskDbContext.CountActiveTasksToTargets(PickingPortTesStations());
        }

        /// <summary>
        /// nan_T 2026-12-13：拣选口占用/释放（messageType=60）时补发拣选口待下发任务。
        /// 每轮把终点为拣选口的在途任务补到 MaxPickingTasks 个为止，按入队时间先入先出。
        /// </summary>
        /// <param name="trigger">触发来源，仅用于日志</param>
        public static void DispatchPendingTasks(string trigger)
        {
            lock (DispatchLock)
            {
                try
                {
                    int dispatched = 0;
                    while (CountActivePickingPortTasks() < MaxPickingTasks)
                    {
                        SortingPendingTask pending = TaskDbContext.GetOldestSortingPendingTask();
                        if (pending == null) break;

                        // 先删队列记录再派单：CreateTask 会按 WmsId 查待下发队列判重，不删会把补发当成重复入队
                        if (TaskDbContext.DeleteSortingPendingTask(pending.Id) <= 0)
                        {
                            LogHelper.Api(nameof(DispatchPendingTasks),
                                $"删除待下发记录失败，本轮停止补发: id={pending.Id}, WmsId={pending.WmsId}", true);
                            break;
                        }

                        WcsReturn result = CreateTask(new WMSTaskDisModel
                        {
                            WmsId = pending.WmsId,
                            Palno = pending.Palno,
                            FromLocation = pending.FromLocation,
                            ToLocation = pending.ToLocation,
                            IfPicking = pending.IfPicking,
                            Num = pending.Num,
                            TaskType = pending.TaskType
                        });
                        dispatched++;
                        LogHelper.Api(nameof(DispatchPendingTasks),
                            $"拣选口待下发补发（触发={trigger}）: WmsId={pending.WmsId}, 托盘={pending.Palno}, 结果={result.msgType} {result.msgText}");

                        if (result.msgType == "E")
                        {
                            // 派单结果待核对：重新入队等下次站点消息再试；WmsId 唯一，重复派单会被判重拦截
                            int requeueId = TaskDbContext.InsertSortingPendingTask(new SortingPendingTask
                            {
                                WmsId = pending.WmsId,
                                Palno = pending.Palno,
                                FromLocation = pending.FromLocation,
                                ToLocation = pending.ToLocation,
                                IfPicking = pending.IfPicking,
                                Num = pending.Num,
                                TaskType = pending.TaskType,
                                CreationTime = pending.CreationTime
                            });
                            LogHelper.Api(nameof(DispatchPendingTasks),
                                $"终点为拣选口的任务派单结果待核对，已重新入待下发队列: WmsId={pending.WmsId}, 队列记录={requeueId}", true);
                            break;
                        }
                        // 参数冲突（F）无法自动重试，记录错误后丢弃队列记录
                        if (result.msgType == "F") break;
                        // 派单过程中又被重新排队（容量未释放）时停止本轮，避免死循环
                        if (TaskDbContext.GetSortingPendingTask(pending.WmsId) != null) break;
                    }
                    if (dispatched > 0)
                        LogHelper.Api(nameof(DispatchPendingTasks), $"本轮补发终点为拣选口的任务 {dispatched} 个（触发={trigger}）");
                }
                catch (Exception ex)
                {
                    LogHelper.Api(nameof(DispatchPendingTasks), $"拣选口待下发补发异常（触发={trigger}）: {ex.Message}", true);
                }
            }
        }

        private static string ResolveReturnTarget(string code)
        {
            string target = AislesCollection.DataList.FirstOrDefault(a => a.WmsReference == code)?.AislesName
                ?? StoragelocationCollection.DataList.FirstOrDefault(s => s.Wmsreference == code)?.Location;
            if (string.IsNullOrWhiteSpace(target))
                throw new InvalidOperationException($"回库目标{code}未配置通道或货位映射");
            return target;
        }

        /// <summary>根据 TES 完成事件维护站点状态，回库只在最终货位完成时释放。</summary>
        public static bool ApplyCompletion(TescorrespondsWms task, WCSTaskFinishModel report)
        {
            StationNameModel station = null;
            bool occupy = false;
            if (task.WmsTaskType == PickingTaskType || task.WmsTaskType == "紧急出库任务")
            {
                station = FindStation(task.TargetLocation); occupy = true;
            }
            else if (task.WmsTaskType == "回库任务" && report.Statu == "PF")
                station = FindStation(task.CurrentPosition);
            if (station == null) return false;

            // 数据库事务提交后，再用实际落库的状态同步站点缓存。
            lock (StateLock)
            {
                TaskDbContext.CompleteSortingStationTask(task, station.TesStationName, occupy, task.Statu);
                var savedStations = TaskDbContext.GetSortingStationStatuses(StationNames);
                foreach (var cached in StationstatusCollection.DataList)
                {
                    var saved = savedStations.SingleOrDefault(s => s.StationCode == cached.StationCode);
                    if (saved != null) cached.Status = saved.Status;
                }
            }
            return true;
        }

        public static void ReleaseStation(string stationCode)
        {
            lock (StateLock)
            {
                var saved = TaskDbContext.ReleaseSortingStation(stationCode);
                foreach (var cached in StationstatusCollection.DataList.Where(s => s.StationCode == stationCode))
                    cached.Status = saved.Status;
                LogHelper.Api(nameof(ReleaseStation), $"站点释放后状态: WMS站点={saved.WmsStationName}, TES站点={stationCode}, 状态={saved.Status}");
            }
        }

        public static void ConfirmCancellation(TescorrespondsWms task)
        {
            if (task == null || (task.WmsTaskType != PickingTaskType && task.WmsTaskType != "紧急出库任务")
                || FindStation(task.TargetLocation) == null) return;
            lock (StateLock)
            {
                var saved = TaskDbContext.CancelSortingTask(task);
                foreach (var cached in StationstatusCollection.DataList.Where(s => s.StationCode == saved.StationCode))
                    cached.Status = saved.Status;
                LogHelper.Api(nameof(ConfirmCancellation), $"TES确认取消: WmsId={task.WmsTaskID}, 站点={saved.WmsStationName}, 状态={saved.Status}");
            }
        }

        private static WcsReturn Result(WMSTaskDisModel model, string type, string text) =>
            new WcsReturn { WmsId = model?.WmsId, msgType = type, msgText = text };
    }
}
