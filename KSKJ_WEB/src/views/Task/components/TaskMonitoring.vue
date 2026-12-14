<template>
  <div class="task-monitoring">
    <!-- 工具栏 -->
    <div class="toolbar">
      <div class="toolbar-left">
        <el-date-picker
          v-model="dateRange"
          type="daterange"
          range-separator="至"
          start-placeholder="开始日期"
          end-placeholder="结束日期"
          style="width: 240px;"
          :shortcuts="dateShortcuts"
          @change="handleDateChange"
        />       
        <el-select 
          v-model="typeFilter" 
          placeholder="任务类型" 
          style="width: 140px;" 
          clearable
          @change="handleFilterChange"
        >
          <el-option label="全部类型" value="" />
          <el-option label="入库任务" value="入库任务" />
          <el-option label="出库任务" value="出库任务" />          
        </el-select>        
        <el-input
          v-model="podIdFilter"
          placeholder="容器号"
          style="width: 140px;"
          clearable
          @change="handleFilterChange"
        >
          <template #prefix>
            <el-icon><Box /></el-icon>
          </template>
        </el-input>
        <el-input
          v-model="locationFilter"
          placeholder="位置"
          style="width: 140px;"
          clearable
          @change="handleFilterChange"
        >
          <template #prefix>
            <el-icon><Location /></el-icon>
          </template>
        </el-input>
        <el-input
          v-model="searchKeyword"
          placeholder="搜索任务ID"
          style="width: 200px;"
          clearable
          @keyup.enter="handleSearch"
          @clear="handleSearch"
        >
          <template #prefix>
            <el-icon><Search /></el-icon>
          </template>
        </el-input>
        <el-button type="primary" @click="handleSearch">
          <el-icon><Search /></el-icon>
          查询
        </el-button>
        <el-button @click="handleReset">
          <el-icon><Refresh /></el-icon>
          重置
        </el-button>
        <el-button type="text" @click="showAdvancedSearch = !showAdvancedSearch">
          <el-icon><Setting /></el-icon>
          {{ showAdvancedSearch ? '收起' : '高级搜索' }}
        </el-button>
      </div>
      <div class="toolbar-right">
        <el-switch
          v-model="autoRefresh"
          active-text="自动刷新"
          inactive-text="手动刷新"
          @change="handleAutoRefreshChange"
        />
        <el-button @click="handleRefresh">
          <el-icon><Refresh /></el-icon>
          刷新
        </el-button>
      </div>
    </div>

    <!-- 高级搜索区域 -->
    <el-collapse-transition>
      <div v-show="showAdvancedSearch" class="advanced-search">
        <el-card>
          <template #header>
            <span>高级搜索</span>
          </template>
          <el-form :model="advancedFilters" label-width="100px">
            <el-row :gutter="20">
              <el-col :span="8">
                <el-form-item label="创建时间">
                  <el-date-picker
                    v-model="advancedFilters.creationTimeRange"
                    type="datetimerange"
                    range-separator="至"
                    start-placeholder="开始时间"
                    end-placeholder="结束时间"
                    style="width: 100%;"
                  />
                </el-form-item>
              </el-col>
              <el-col :span="8">
                <el-form-item label="完成时间">
                  <el-date-picker
                    v-model="advancedFilters.completionTimeRange"
                    type="datetimerange"
                    range-separator="至"
                    start-placeholder="开始时间"
                    end-placeholder="结束时间"
                    style="width: 100%;"
                  />
                </el-form-item>
              </el-col>
              <el-col :span="8">
                <el-form-item label="执行时长">
                  <el-input-number
                    v-model="advancedFilters.minDuration"
                    placeholder="最小时长(分钟)"
                    :min="0"
                    style="width: 48%;"
                  />
                  <span style="margin: 0 2%;">-</span>
                  <el-input-number
                    v-model="advancedFilters.maxDuration"
                    placeholder="最大时长(分钟)"
                    :min="0"
                    style="width: 48%;"
                  />
                </el-form-item>
              </el-col>
            </el-row>
            <el-row :gutter="20">
              <el-col :span="8">
                <el-form-item label="任务优先级">
                  <el-select v-model="advancedFilters.priority" placeholder="请选择优先级" clearable>
                    <el-option label="最高" value="1" />
                    <el-option label="高" value="2" />
                    <el-option label="中" value="3" />
                    <el-option label="低" value="4" />
                    <el-option label="最低" value="5" />
                  </el-select>
                </el-form-item>
              </el-col>
              <el-col :span="8">
                <el-form-item label="异常类型">
                  <el-select v-model="advancedFilters.exceptionType" placeholder="请选择异常类型" clearable>
                    <el-option label="外形检测报警" value="外形检测报警" />
                    <el-option label="任务失败" value="任务失败" />
                    <el-option label="超时任务" value="超时任务" />
                  </el-select>
                </el-form-item>
              </el-col>
              <el-col :span="8">
                <el-form-item>
                  <el-button type="primary" @click="handleAdvancedSearch">搜索</el-button>
                  <el-button @click="handleAdvancedReset">重置</el-button>
                </el-form-item>
              </el-col>
            </el-row>
          </el-form>
        </el-card>
      </div>
    </el-collapse-transition>

    <!-- 查询结果统计 -->
    <div class="search-result-info">
      <el-text type="info">
        共找到 {{ pagination.total }} 条记录
        <template v-if="hasActiveFilters">
          （
          <el-button type="primary" link @click="handleReset">清除所有筛选条件</el-button>
          ）
        </template>
      </el-text>
      <div class="quick-stats">
        <el-text type="success">执行中: {{ executingTasks.length }}</el-text>
        <el-text type="warning">待执行: {{ pendingTasks.length }}</el-text>
        <el-text type="danger">异常: {{ exceptionTasks.length }}</el-text>
      </div>
    </div>

    <!-- 监控概览 -->
    <el-row :gutter="20" class="overview-cards">
      <el-col :span="6">
        <el-card>
          <div class="overview-item">
            <div class="overview-icon executing">
              <el-icon><VideoPlay /></el-icon>
            </div>
            <div class="overview-content">
              <div class="overview-title">执行中任务</div>
              <div class="overview-value">{{ executingTasks.length }}</div>
              <div class="overview-trend">
                <el-icon v-if="taskTrend.executing > 0" color="#ff4d4f"><ArrowUp /></el-icon>
                <el-icon v-else-if="taskTrend.executing < 0" color="#52c41a"><ArrowDown /></el-icon>
                <span :class="getTrendClass(taskTrend.executing)">
                  {{ Math.abs(taskTrend.executing) }}
                </span>
              </div>
            </div>
          </div>
        </el-card>
      </el-col>
      <el-col :span="6">
        <el-card>
          <div class="overview-item">
            <div class="overview-icon completed">
              <el-icon><Check /></el-icon>
            </div>
            <div class="overview-content">
              <div class="overview-title">今日完成</div>
              <div class="overview-value">{{ todayCompletedTasks }}</div>
              <div class="overview-trend">
                <el-icon v-if="taskTrend.completed > 0" color="#52c41a"><ArrowUp /></el-icon>
                <el-icon v-else-if="taskTrend.completed < 0" color="#ff4d4f"><ArrowDown /></el-icon>
                <span :class="getTrendClass(taskTrend.completed)">
                  {{ Math.abs(taskTrend.completed) }}
                </span>
              </div>
            </div>
          </div>
        </el-card>
      </el-col>
      <el-col :span="6">
        <el-card>
          <div class="overview-item">
            <div class="overview-icon exception">
              <el-icon><Warning /></el-icon>
            </div>
            <div class="overview-content">
              <div class="overview-title">异常任务</div>
              <div class="overview-value">{{ exceptionTasks.length }}</div>
              <div class="overview-trend">
                <el-icon v-if="taskTrend.exception > 0" color="#ff4d4f"><ArrowUp /></el-icon>
                <el-icon v-else-if="taskTrend.exception < 0" color="#52c41a"><ArrowDown /></el-icon>
                <span :class="getTrendClass(taskTrend.exception)">
                  {{ Math.abs(taskTrend.exception) }}
                </span>
              </div>
            </div>
          </div>
        </el-card>
      </el-col>
      <el-col :span="6">
        <el-card>
          <div class="overview-item">
            <div class="overview-icon efficiency">
              <el-icon><TrendCharts /></el-icon>
            </div>
            <div class="overview-content">
              <div class="overview-title">执行效率</div>
              <div class="overview-value">{{ executionEfficiency }}%</div>
              <div class="overview-trend">
                <el-icon v-if="taskTrend.efficiency > 0" color="#52c41a"><ArrowUp /></el-icon>
                <el-icon v-else-if="taskTrend.efficiency < 0" color="#ff4d4f"><ArrowDown /></el-icon>
                <span :class="getTrendClass(taskTrend.efficiency)">
                  {{ Math.abs(taskTrend.efficiency) }}%
                </span>
              </div>
            </div>
          </div>
        </el-card>
      </el-col>
    </el-row>

    <!-- 实时监控 -->
    <el-card>
      <template #header>
        <span>任务最新记录</span>
        <div style="float: right;">
          <el-button type="text" @click="handleRefresh">
            <el-icon><Refresh /></el-icon>
            刷新
          </el-button>
          <el-button type="text" @click="handleColumnSettings">
            <el-icon><Setting /></el-icon>
            列设置
          </el-button>
        </div>
      </template>
      
      <el-dialog v-model="columnSettingsVisible" title="列设置" width="600px">
        <el-checkbox-group v-model="visibleColumns">
          <el-row :gutter="20">
            <el-col :span="8" v-for="column in allColumns" :key="column.key">
              <el-checkbox :label="column.key">{{ column.title }}</el-checkbox>
            </el-col>
          </el-row>
        </el-checkbox-group>
        <template #footer>
          <el-button @click="columnSettingsVisible = false">取消</el-button>
          <el-button type="primary" @click="saveColumnSettings">确定</el-button>
        </template>
      </el-dialog>

      <el-table
        :data="filteredTaskList"
        v-loading="loading"
        style="width: 100%"
        @sort-change="handleSortChange"
        :default-sort="{ prop: 'CreationTime', order: 'descending' }"
        @selection-change="handleSelectionChange"
      >
        <el-table-column type="selection" width="55" />
        <el-table-column 
          v-if="visibleColumns.includes('TesTaskID')"
          prop="TesTaskID" 
          label="TES任务ID" 
          width="150" 
          sortable="custom" 
          fixed
        />
        <el-table-column 
          v-if="visibleColumns.includes('WmsTaskID')"
          prop="WmsTaskID" 
          label="上位系统任务ID" 
          width="150" 
          sortable="custom" 
          fixed
        />
        <el-table-column 
          v-if="visibleColumns.includes('WmsTaskType')"
          prop="WmsTaskType" 
          label="类型" 
          width="120"
        >
          <template #default="{ row }">
            <el-tag size="small">{{ row.WmsTaskType }}</el-tag>
          </template>
        </el-table-column>
        <el-table-column 
          v-if="visibleColumns.includes('Statu')"
          prop="Statu" 
          label="状态" 
          width="120"
        >
          <template #default="{ row }">
            <el-tag size="small" :type="getStatusType(row.Statu)">
              {{ row.Statu }}
            </el-tag>
          </template>
        </el-table-column>
        <!-- ✅ 新增：优先级列 -->
        <el-table-column 
          v-if="visibleColumns.includes('Priority')"
          prop="Priority" 
          label="优先级" 
          width="100" 
          sortable="custom"
        >
          <template #default="{ row }">
            <el-tag :type="getPriorityType(row.Priority)" size="small">
              {{ getPriorityLabel(row.Priority) }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column 
          v-if="visibleColumns.includes('Podid')"
          prop="Podid" 
          label="容器号" 
          width="120" 
        />
        <el-table-column
          v-if="visibleColumns.includes('CurrentPosition')"
          prop="CurrentPosition"
          label="起始位置"
          width="120"
        >
          <!-- NAN_T 2026-10-09: 起始位置优先显示 WMS 站点名称，映射不到则显示原 TES 值 -->
          <template #default="{ row }">{{ toWmsStationName(row.CurrentPosition) }}</template>
        </el-table-column>
        <el-table-column
          v-if="visibleColumns.includes('TargetLocation')"
          prop="TargetLocation"
          label="目标位置"
          width="120"
        >
          <!-- NAN_T 2026-10-09: 目标位置优先显示 WMS 站点名称，映射不到则显示原 TES 值 -->
          <template #default="{ row }">{{ toWmsStationName(row.TargetLocation) }}</template>
        </el-table-column>
        <!-- NAN_T 2026-09-24: 任务节点（跨地图移库阶段）列 -->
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
        <!-- NAN_T 2026-09-24: 输送线（PLC）指令类型列 -->
        <el-table-column
          v-if="visibleColumns.includes('ConveMessType')"
          prop="ConveMessType"
          label="指令类型"
          width="100"
        >
          <template #default="{ row }">
            <el-tag v-if="row.ConveMessType" size="small" type="warning">{{ row.ConveMessType }}</el-tag>
            <span v-else>-</span>
          </template>
        </el-table-column>
        <!-- NAN_T 2026-09-24: 关联任务数（同一 WMS 任务号下的记录条数） -->
        <el-table-column
          v-if="visibleColumns.includes('SubTaskCount')"
          prop="SubTaskCount"
          label="关联数"
          width="90"
        >
          <template #default="{ row }">
            <el-tag v-if="row.SubTaskCount > 1" size="small" type="success">{{ row.SubTaskCount }}</el-tag>
            <span v-else>{{ row.SubTaskCount || 1 }}</span>
          </template>
        </el-table-column>
        <el-table-column
          v-if="visibleColumns.includes('AGVId')"
          prop="AGVId" 
          label="AGV设备" 
          width="120" 
        />
        <el-table-column 
          v-if="visibleColumns.includes('CreationTime')"
          prop="CreationTime" 
          label="创建时间" 
          width="150" 
          sortable="custom"
        >
          <template #default="{ row }">
            {{ formatTime(row.CreationTime) }}
          </template>
        </el-table-column>
        <el-table-column 
          v-if="visibleColumns.includes('CompletionTime')"
          prop="CompletionTime" 
          label="结束时间" 
          width="150" 
          sortable="custom"
        >
          <template #default="{ row }">
            {{ formatTime(row.CompletionTime) }}
          </template>
        </el-table-column>
        <el-table-column 
          v-if="visibleColumns.includes('Duration')"
          prop="Duration" 
          label="执行时长" 
          width="120" 
          sortable="custom"
        >
          <template #default="{ row }">
            {{ calculateDuration(row) }}
          </template>
        </el-table-column>
        <el-table-column 
          label="操作" 
          width="200" 
          fixed="right"
        >
          <template #default="{ row }">
            <el-button type="text" size="small" @click="handleViewDetail(row)">详情</el-button>
            <el-button 
              type="text" 
              size="small" 
              @click="handleRetry(row)" 
              v-if="row.Statu === '任务失败'"
              :disabled="retryLoading"
            >
              重试
            </el-button>
            <el-button
              type="text"
              size="small"
              @click="handleCancel(row)"
              v-if="['待执行'].includes(row.Statu)"
              :disabled="cancelLoading"
            >
              取消
            </el-button>
            <!-- nan_T 2026-12-14：宁波后端未提供手工上报 WMS 完成接口，移除此按钮 -->
          </template>
        </el-table-column>
      </el-table>

      <div class="pagination-container">
        <el-pagination
          v-model:current-page="pagination.page"
          v-model:page-size="pagination.pageSize"
          :total="pagination.total"
          :page-sizes="[10, 20, 50, 100]"
          layout="total, sizes, prev, pager, next, jumper"
          @size-change="handleSizeChange"
          @current-change="handleCurrentChange"
        />
      </div>
    </el-card>

    <!-- 任务详情对话框 -->
    <el-dialog v-model="detailVisible" title="任务详情" width="900px">
      <div v-if="currentTask">
        <el-tabs v-model="detailActiveTab" class="detail-tabs">
          <el-tab-pane label="基本信息" name="basic">
            <el-descriptions :column="2" border>
              <el-descriptions-item label="TES任务ID">{{ currentTask.TesTaskID }}</el-descriptions-item>
              <el-descriptions-item label="WMS任务ID">{{ currentTask.WmsTaskID }}</el-descriptions-item>
              <el-descriptions-item label="任务类型">
                <el-tag>{{ currentTask.WmsTaskType }}</el-tag>
              </el-descriptions-item>
              <el-descriptions-item label="状态">
                <el-tag :type="getStatusType(currentTask.Statu)">
                  {{ currentTask.Statu }}
                </el-tag>
              </el-descriptions-item>
              <!-- ✅ 新增：优先级显示 -->
              <el-descriptions-item label="优先级">
                <el-tag :type="getPriorityType(currentTask.Priority)">
                  {{ getPriorityLabel(currentTask.Priority) }}
                </el-tag>
              </el-descriptions-item>
              <el-descriptions-item label="容器号">{{ currentTask.Podid }}</el-descriptions-item>
              <!-- NAN_T 2026-10-09: 起始/目标位置优先显示 WMS 站点名称 -->
              <el-descriptions-item label="起始位置">{{ toWmsStationName(currentTask.CurrentPosition) }}</el-descriptions-item>
              <el-descriptions-item label="目标位置">{{ toWmsStationName(currentTask.TargetLocation) }}</el-descriptions-item>
              <el-descriptions-item label="创建时间">{{ formatTime(currentTask.CreationTime) }}</el-descriptions-item>
              <el-descriptions-item label="结束时间">{{ formatTime(currentTask.CompletionTime) }}</el-descriptions-item>
              <el-descriptions-item label="执行时长" :span="2">{{ calculateDuration(currentTask) }}</el-descriptions-item>
            </el-descriptions>
          </el-tab-pane>
          
          <!-- NAN_T 2026-09-24: 关联任务（同一 WMS 任务号下的所有记录） -->
          <el-tab-pane label="关联任务" name="related">
            <div v-if="relatedLoading" class="loading-container">
              <el-icon class="is-loading"><Loading /></el-icon>
              <span>加载中...</span>
            </div>
            <div v-else>
              <el-text type="info">
                同一 WMS 任务号 "{{ currentTask.WmsTaskID || currentTask.WcsId }}" 下共 {{ relatedTasks.length }} 条关联任务
              </el-text>
              <el-table :data="relatedTasks" size="small" border stripe style="margin-top: 10px;">
                <el-table-column prop="WcsId" label="WCS任务号" width="200" show-overflow-tooltip />
                <el-table-column prop="TesTaskID" label="TES任务ID" width="150" show-overflow-tooltip />
                <el-table-column prop="WmsTaskType" label="类型" width="110">
                  <template #default="{ row }">
                    <el-tag size="small">{{ row.WmsTaskType }}</el-tag>
                  </template>
                </el-table-column>
                <el-table-column prop="Statu" label="状态" width="120">
                  <template #default="{ row }">
                    <el-tag size="small" :type="getStatusType(row.Statu)">{{ row.Statu }}</el-tag>
                  </template>
                </el-table-column>
                <!-- NAN_T 2026-10-09: 关联任务起始/目标位置优先显示 WMS 站点名称 -->
                <el-table-column prop="CurrentPosition" label="起始位置" width="110" show-overflow-tooltip>
                  <template #default="{ row }">{{ toWmsStationName(row.CurrentPosition) }}</template>
                </el-table-column>
                <el-table-column prop="TargetLocation" label="目标位置" width="110" show-overflow-tooltip>
                  <template #default="{ row }">{{ toWmsStationName(row.TargetLocation) }}</template>
                </el-table-column>
                <el-table-column prop="MoveStage" label="任务节点" width="110">
                  <template #default="{ row }">{{ row.MoveStage || '-' }}</template>
                </el-table-column>
                <el-table-column prop="ConveMessType" label="指令类型" width="100">
                  <template #default="{ row }">{{ row.ConveMessType || '-' }}</template>
                </el-table-column>
                <el-table-column prop="CreationTime" label="创建时间" width="160">
                  <template #default="{ row }">{{ formatTime(row.CreationTime) }}</template>
                </el-table-column>
                <el-table-column prop="CompletionTime" label="完成时间" width="160">
                  <template #default="{ row }">{{ formatTime(row.CompletionTime) }}</template>
                </el-table-column>
              </el-table>
            </div>
          </el-tab-pane>

          <el-tab-pane label="API日志" name="apiLogs">
            <div v-if="apiLogsLoading" class="loading-container">
              <el-icon class="is-loading"><Loading /></el-icon>
              <span>加载日志中...</span>
            </div>
            <div v-else>
              <div class="log-filter">
                <el-text type="info">
                  显示容器号 "{{ currentTask.Podid }}" 的最新API日志（共 {{ apiLogs.length }} 条）
                </el-text>
                <el-button type="primary" size="small" @click="loadApiLogs" :loading="apiLogsLoading">
                  <el-icon><Refresh /></el-icon>
                  刷新日志
                </el-button>
              </div>
              <div class="api-logs-list">
                <el-table :data="apiLogs" size="small" border stripe>
                  <el-table-column prop="id" label="日志ID" width="150" />
                  <el-table-column prop="Level" label="级别" width="80">
                    <template #default="{ row }">
                      <el-tag :type="getLogLevelType(row.Level)" size="small">
                        {{ getLogLevelText(row.Level) }}
                      </el-tag>
                    </template>
                  </el-table-column>
                  <el-table-column prop="Message" label="日志内容" min-width="200" show-overflow-tooltip />
                  <el-table-column prop="Operation" label="操作描述" min-width="150" show-overflow-tooltip />
                  <el-table-column prop="CreateTime" label="创建时间" width="150">
                    <template #default="{ row }">
                      {{ formatTime(row.CreateTime) }}
                    </template>
                  </el-table-column>
                  <el-table-column label="操作" width="120" fixed="right">
                    <template #default="{ row }">
                      <el-button type="text" size="small" @click="handleViewLogDetail(row)">查看</el-button>
                      <el-button type="text" size="small" @click="handleResendApi(row)" :disabled="!canResend(row)">重发</el-button>
                    </template>
                  </el-table-column>
                </el-table>
              </div>
            </div>
          </el-tab-pane>
        </el-tabs>
      </div>
      <template #footer>
        <span class="dialog-footer">
          <el-button @click="detailVisible = false">关闭</el-button>
          <el-button 
            v-if="showForceCompleteButton"
            type="danger" 
            :loading="forceCompleteLoading" 
            @click="handleForceComplete"
          >
            任务强制完成
          </el-button>
        </span>
      </template>
    </el-dialog>

    <!-- 日志详情对话框 -->
    <el-dialog
      v-model="logDetailVisible"
      :title="logDetailDialogTitle"
      width="800px"
      class="log-detail-dialog"
    >
      <div v-if="currentLog" class="log-detail">
        <el-tabs v-model="logDetailActiveTab" class="detail-tabs">
          <el-tab-pane label="基本信息" name="basic">
            <div class="basic-info-grid">
              <div class="info-item"><label>日志ID：</label><span>{{ currentLog.id }}</span></div>
              <div class="info-item"><label>级别：</label><el-tag :type="getLogLevelType(currentLog.level)">{{ getLogLevelText(currentLog.level) }}</el-tag></div>
              <div class="info-item full-width"><label>日志内容：</label><div class="auto-wrap-content">{{ currentLog.message }}</div></div>
              <div class="info-item full-width"><label>操作描述：</label><span>{{ currentLog.operation }}</span></div>
              <div class="info-item"><label>模块名称：</label><span>{{ currentLog.module }}</span></div>
              <div class="info-item"><label>日志类型：</label><span>{{ currentLog.logType }}</span></div>
              <div class="info-item"><label>创建时间：</label><span>{{ formatTime(currentLog.createTime) }}</span></div>
            </div>
          </el-tab-pane>
          <el-tab-pane label="详细内容" name="details">
            <div class="details-content">
              <div class="content-actions">
                <el-button type="primary" size="small" @click="copyLogDetails">复制内容</el-button>
                <el-button type="success" size="small" @click="formatLogDetails">格式化</el-button>
              </div>
              <div class="details-editor">
                <el-input v-model="logDetailsContent" type="textarea" :rows="15" readonly resize="none" class="details-textarea" />
              </div>
            </div>
          </el-tab-pane>
          <el-tab-pane label="JSON数据" name="json" v-if="extractedJson">
            <div class="json-content">
              <div class="content-actions">
                <el-button type="primary" size="small" @click="copyJson">复制JSON</el-button>
                <el-button type="primary" @click="handleResendFromLogDetail">重发此API请求</el-button>
              </div>
              <div class="json-editor">
                <el-input v-model="extractedJson" type="textarea" :rows="10" readonly resize="none" class="json-textarea" />
              </div>
            </div>
          </el-tab-pane>
        </el-tabs>
      </div>
    </el-dialog>

    <!-- 重发API对话框 -->
    <el-dialog v-model="resendVisible" title="重发API请求" width="600px">
      <div v-if="currentLog" class="resend-dialog">
        <div class="operator-info" style="margin-bottom: 15px; padding: 8px; background: #f5f5f5; border-radius: 4px;">
          <el-text type="info">当前操作者: {{ getCurrentUsername() }}</el-text>
        </div>
        <el-form label-width="100px">
          <el-form-item label="API地址">
            <el-input v-model="resendForm.apiUrl" readonly />
          </el-form-item>
          <el-form-item label="请求参数">
            <el-input v-model="resendForm.requestData" type="textarea" :rows="8" readonly />
          </el-form-item>
        </el-form>
        <div class="dialog-footer">
          <el-button @click="resendVisible = false">取消</el-button>
          <el-button type="primary" :loading="resendLoading" @click="confirmResend">确认重发</el-button>
        </div>
      </div>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted, onUnmounted, reactive, computed } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import { 
  Box, Location, Search, Refresh, Setting, 
  VideoPlay, Check, Warning, 
  TrendCharts, Loading, ArrowUp, ArrowDown
} from '@element-plus/icons-vue'
import { taskApi, faultApi, stationNameApi, storagelocationApi } from '@/api'
import type { StationNameMap } from '@/api'
import type { Task, log } from '@/types'

// 响应式数据
const loading = ref(false)
const retryLoading = ref(false)
const cancelLoading = ref(false)

// NAN_T 2026-10-09: 站点名称映射 TesStationName → WmsStationName（站点没有 WMS 名时回退原值）
const stationMap = ref<Map<string, string>>(new Map())
// NAN_T 2026-10-14: 货位映射 TES Location → WMS Wmsreference，供起始/终点位置展示 WMS 货位地址
const storageMap = ref<Map<string, string>>(new Map())

// NAN_T 2026-10-09: 把 TES 站点名转成 WMS 站点名，映射不到则返回原值
// NAN_T 2026-10-14: 先查站点映射（PLC工位号/TES站点→WMS站点名），查不到再查货位映射（TES Location→WMS货位地址），都查不到返回原值
const toWmsStationName = (tesName?: string): string => {
  if (!tesName) return '-'
  return stationMap.value.get(tesName) || storageMap.value.get(tesName) || tesName
}

// NAN_T 2026-10-09: 加载站点名称映射表
// 同一条记录可能同时有 TesStationName 和 WmsStationName（直接映射）；
// 也可能分开存（Tes 记录和 WMS 记录通过 PLCStationName 关联），故用 PLC 桥梁补充映射
// NAN_T 2026-10-14: 后端返回 camelCase 字段；stationMap 的 key 同时包含 TesStationName 和 PLCStationName，
// 使得实时监控里的 PLC 工位号（如 6004）也能映射到 WMS 名（如 PORT02）展示
const loadStationNames = async () => {
  try {
    const res = await stationNameApi.getList()
    const list = res.data || []
    const m = new Map<string, string>()          // key: TesStationName 或 PLCStationName → WmsStationName
    const plcToWms = new Map<string, string>()   // PLCStationName → WmsStationName
    const tesToPlc = new Map<string, string>()   // TesStationName → PLCStationName
    list.forEach((s: StationNameMap) => {
      const wms = s.wmsStationName || ''
      const plc = s.plcStationName || ''
      const tes = s.tesStationName || ''
      if (plc && wms) {
        plcToWms.set(plc, wms)
        m.set(plc, wms)   // PLC 工位号直接映射，供 CurrentPosition/TargetLocation 展示
      }
      if (tes && plc) {
        tesToPlc.set(tes, plc)
      }
      // 同一条记录同时有两者，直接映射
      if (tes && wms) {
        m.set(tes, wms)
      }
    })
    // 通过 PLC 桥梁补充映射：TES → PLC → WMS
    tesToPlc.forEach((plc, tes) => {
      if (!m.has(tes)) {
        const wms = plcToWms.get(plc)
        if (wms) m.set(tes, wms)
      }
    })
    stationMap.value = m
  } catch (e) {
    console.error('加载站点名称映射失败:', e)
  }
}

// NAN_T 2026-10-14: 加载货位映射 TES Location → WMS Wmsreference（站点映射不到时用于货位展示）
const loadStorageNames = async () => {
  try {
    const res = await storagelocationApi.getList({ pageIndex: 1, pageSize: 99999 })
    const list = (res.data as any)?.list || (res.data as any)?.records || (res.data as any) || []
    const m = new Map<string, string>()
    list.forEach((s: any) => {
      const loc = s.location || s.Location || ''
      const wms = s.wmsreference || s.Wmsreference || ''
      if (loc && wms) m.set(loc, wms)
    })
    storageMap.value = m
  } catch (e) {
    console.error('加载货位映射失败:', e)
  }
}
const dateRange = ref<[Date, Date] | null>(null)
const taskStatusFilter = ref('')
const typeFilter = ref('')
const agvFilter = ref('')
const searchKeyword = ref('')
const podIdFilter = ref('')
const locationFilter = ref('')
const showAdvancedSearch = ref(false)
const autoRefresh = ref(true)
const detailVisible = ref(false)
// NAN_T 2026-09-24: 关联任务（同一 WMS 任务号下的所有记录）
const relatedTasks = ref<Task[]>([])
const relatedLoading = ref(false)
const columnSettingsVisible = ref(false)
const currentTask = ref<Task | null>(null)
const detailActiveTab = ref('basic')
const selectedTaskId = ref<string>('')
const selectedRows = ref<Task[]>([])

// API日志相关
const apiLogs = ref<log[]>([])
const apiLogsLoading = ref(false)
const logDetailVisible = ref(false)
const currentLog = ref<log | null>(null)
const logDetailActiveTab = ref('basic')
const logDetailsContent = ref('')
const extractedJson = ref<string>('')

// 强制完成任务相关
const forceCompleteLoading = ref(false)

// 重发API相关
const resendVisible = ref(false)
const resendLoading = ref(false)

// 高级搜索条件
const advancedFilters = reactive({
  creationTimeRange: null as [Date, Date] | null,
  completionTimeRange: null as [Date, Date] | null,
  minDuration: null as number | null,
  maxDuration: null as number | null,
  priority: '',      // 存储数字字符串 '1'~'5'
  exceptionType: ''
})

// 日期快捷选项
const dateShortcuts = [
  {
    text: '今天',
    value: () => {
      const start = new Date()
      start.setHours(0, 0, 0, 0)
      const end = new Date()
      end.setHours(23, 59, 59, 999)
      return [start, end]
    }
  },
  {
    text: '昨天',
    value: () => {
      const start = new Date()
      start.setDate(start.getDate() - 1)
      start.setHours(0, 0, 0, 0)
      const end = new Date()
      end.setDate(end.getDate() - 1)
      end.setHours(23, 59, 59, 999)
      return [start, end]
    }
  },
  {
    text: '最近24小时',
    value: () => {
      const end = new Date()
      const start = new Date()
      start.setHours(start.getHours() - 24)
      return [start, end]
    }
  },
  {
    text: '最近7天',
    value: () => {
      const end = new Date()
      end.setHours(23, 59, 59, 999)
      const start = new Date()
      start.setDate(start.getDate() - 7)
      start.setHours(0, 0, 0, 0)
      return [start, end]
    }
  }
]

// 数据
const taskList = ref<Task[]>([])
const exceptionLogs = ref<any[]>([])

// 分页
const pagination = reactive({
  page: 1,
  pageSize: 20,
  total: 0
})

// 排序
const sortConfig = reactive({
  prop: '',
  order: ''
})

// 任务趋势数据
const taskTrend = reactive({
  executing: 0,
  completed: 0,
  exception: 0,
  efficiency: 0
})

// 选中的任务信息
const selectedTaskInfo = ref<{
  taskId: string;
  containerNo?: string;
  currentStatus?: string;
  createTime?: string;
} | null>(null)

// 重发表单
const resendForm = reactive({
  apiUrl: '',
  requestData: ''
})

// 上次任务数据用于比较趋势
let lastTaskData = {
  executing: 0,
  completed: 0,
  exception: 0,
  efficiency: 0
}

// 定时器
let refreshTimer: NodeJS.Timeout | null = null

// 列设置（✅ 增加 Priority）
const allColumns = [
  { key: 'TesTaskID', title: 'TES任务ID' },
  { key: 'WmsTaskID', title: 'WMS任务ID' },
  { key: 'WmsTaskType', title: '任务类型' },
  { key: 'Statu', title: '状态' },
  { key: 'Priority', title: '优先级' },   // ✅ 新增
  { key: 'Podid', title: '容器号' },
  { key: 'CurrentPosition', title: '起始位置' },
  { key: 'TargetLocation', title: '目标位置' },
  { key: 'MoveStage', title: '任务节点' },   // NAN_T 2026-09-24: 跨地图移库阶段
  { key: 'ConveMessType', title: '指令类型' },   // NAN_T 2026-09-24: 输送线任务指令类型
  { key: 'SubTaskCount', title: '关联数' },   // NAN_T 2026-09-24: 同一WMS任务号下的关联任务条数
  { key: 'AGVId', title: 'AGV设备' },
  { key: 'CreationTime', title: '创建时间' },
  { key: 'CompletionTime', title: '结束时间' },
  { key: 'Duration', title: '执行时长' }
]

// ✅ 默认显示优先级列
const visibleColumns = ref(['TesTaskID', 'WmsTaskID', 'WmsTaskType', 'Statu', 'Priority', 'Podid', 'CurrentPosition', 'TargetLocation', 'MoveStage', 'ConveMessType', 'SubTaskCount', 'CreationTime'])

// 计算属性
const detailDialogTitle = computed(() => {
  return currentLog.value ? `日志详情 - ${currentLog.value.id}` : '日志详情'
})

const logDetailDialogTitle = computed(() => {
  return currentLog.value ? `API日志详情 - ${currentLog.value.id}` : 'API日志详情'
})

const executingTasks = computed(() => {
  return taskList.value.filter(task => 
    ['入库开始执行', '穿梭车开始执行', '通道请求深度'].includes(task.Statu)
  )
})

const pendingTasks = computed(() => {
  return taskList.value.filter(task => task.Statu === '待执行')
})

const exceptionTasks = computed(() => {
  return taskList.value.filter(task => 
    ['空取', '入库双重'].includes(task.Statu)
  )
})

const todayCompletedTasks = computed(() => {
  const today = new Date().toDateString()
  return taskList.value.filter(task => 
    ['托盘入库完毕', '输送机出库完成'].includes(task.Statu) && 
    task.CompletionTime && 
    new Date(task.CompletionTime).toDateString() === today
  ).length
})

const executionEfficiency = computed(() => {
  if (taskList.value.length === 0) return 0
  const completedTasks = taskList.value.filter(task => 
    ['托盘入库完毕', '输送机出库完成'].includes(task.Statu)
  ).length
  return Math.round((completedTasks / taskList.value.length) * 100)
})

// 是否有活跃的筛选条件
const hasActiveFilters = computed(() => {
  return taskStatusFilter.value || 
         typeFilter.value || 
         agvFilter.value ||
         searchKeyword.value || 
         podIdFilter.value || 
         locationFilter.value ||
         dateRange.value !== null
})

// 过滤后的任务列表
const filteredTaskList = computed(() => {
  return taskList.value
})

// ---- 显示强制完成按钮条件 ----
const showForceCompleteButton = computed(() => {
  if (!currentTask.value) return false
  if (currentTask.value.WmsTaskType !== '出库任务') return false
  const executingStatuses = ['出库开始执行', '出库执行中', '输送机出库执行中']
  return executingStatuses.includes(currentTask.value.Statu)
})

// ✅ 优先级辅助函数
const getPriorityType = (priority?: number | string) => {
  // nan_T 2026-12-15：宁波后端没有 Priority 字段，缺失时不能直接比较/调用 toString，否则表格行渲染报错
  if (priority === undefined || priority === null || priority === '') return 'info'
  const value = Number(priority)
  if (Number.isNaN(value)) return 'info'
  if (value <= 2) return 'danger'
  if (value === 3) return 'warning'
  return 'info'
}
const getPriorityLabel = (priority?: number | string) => {
  if (priority === undefined || priority === null || priority === '') return '-'
  const map: Record<number, string> = { 1: '最高', 2: '高', 3: '中', 4: '低', 5: '最低' }
  return map[Number(priority)] || String(priority)
}

// 获取状态标签类型
const getStatusType = (status: string) => {
  // nan_T 2026-12-14：状态值对齐宁波后端（TescorrespondsWms.Statu）
  const successStatus = ['托盘入库完毕', '输送机出库完成', '拆膜完成', '异常处理完成', '任务完成'];
  const warningStatus = ['待执行', '任务创建中', '首段任务创建中', '派单结果待核对', '开始执行任务', '入库开始执行', '穿梭车开始执行', '通道请求深度', '到达拣选点', 'YC'];
  const errorStatus = ['空取', '空取货', '入库双重', '其它异常', '任务失败'];
  
  if (successStatus.includes(status)) return 'success';
  if (warningStatus.includes(status)) return 'warning';
  if (errorStatus.includes(status)) return 'danger';
  return 'info';
};

// 获取日志级别文本
const getLogLevelText = (level: string) => {
  const map: Record<string, string> = {
    info: '信息',
    warning: '警告',
    error: '错误',
    critical: '严重'
  }
  return map[level] || level
}

// 获取日志级别类型
const getLogLevelType = (level: string) => {
  const map: Record<string, string> = {
    info: 'info',
    warning: 'warning',
    error: 'danger',
    critical: 'danger'
  }
  return map[level] || 'info'
}

// 检查是否可以重发
const canResend = (row: log) => {
  if (!row.details) return false
  
  const { apiUrl, requestData } = parseDetails(row.details)
  return !!(apiUrl && requestData)
}

// 解析详情数据
const parseDetails = (details: string) => {
  try {
    console.log('开始解析详情，原始内容:', details)
    
    try {
      const parsed = JSON.parse(details)
      if (parsed.apiUrl || parsed.requestUrl) {
        console.log('方法1成功 - 直接解析API日志:', parsed)
        return {
          apiUrl: parsed.apiUrl || parsed.requestUrl,
          requestData: JSON.stringify(parsed.requestData || parsed.parameters || parsed.data, null, 2)
        }
      }
    } catch (e) {
      console.log('方法1失败 - 直接解析失败')
    }
    
    const urlPatterns = [
      /请求路径\s*[:：]\s*(\S+)/,
      /请求地址\s*[:：]\s*(\S+)/,
      /apiUrl\s*[:：]\s*(\S+)/,
      /url\s*[:：]\s*(\S+)/
    ]
    
    let apiUrl = ''
    for (const pattern of urlPatterns) {
      const urlMatch = details.match(pattern)
      if (urlMatch && urlMatch[1]) {
        apiUrl = urlMatch[1].trim()
        console.log('提取到API URL:', apiUrl)
        break
      }
    }
    
    const jsonPatterns = [
      /完整请求参数JSON\s*[:：]\s*(\{[\s\S]*?\})(?=\s|$)/,
      /请求参数\s*[:：]\s*(\{[\s\S]*?\})(?=\s|$)/,
      /parameters\s*[:：]\s*(\{[\s\S]*?\})(?=\s|$)/,
      /data\s*[:：]\s*(\{[\s\S]*?\})(?=\s|$)/,
      /requestData\s*[:：]\s*(\{[\s\S]*?\})(?=\s|$)/
    ]
    
    let requestData = ''
    for (const pattern of jsonPatterns) {
      const jsonMatch = details.match(pattern)
      if (jsonMatch && jsonMatch[1]) {
        try {
          const parsedJson = JSON.parse(jsonMatch[1])
          requestData = JSON.stringify(parsedJson, null, 2)
          console.log('方法2成功 - 提取JSON参数:', parsedJson)
          break
        } catch (e) {
          console.log('JSON解析失败，尝试修复格式:', e)
        }
      }
    }
    
    return { apiUrl, requestData }
  } catch (error) {
    console.error('解析详情失败:', error)
    return { apiUrl: '', requestData: '' }
  }
}

// 获取趋势样式
const getTrendClass = (value: number) => {
  return value > 0 ? 'trend-up' : value < 0 ? 'trend-down' : 'trend-neutral'
}

// 计算执行时长
const calculateDuration = (task: Task) => {
  if (!task.CreationTime) return '-'
  const startTime = new Date(task.CreationTime).getTime()
  const endTime = task.CompletionTime ? new Date(task.CompletionTime).getTime() : Date.now()
  const duration = endTime - startTime
  const minutes = Math.floor(duration / (1000 * 60))
  const hours = Math.floor(minutes / 60)
  const remainingMinutes = minutes % 60
  
  if (hours > 0) {
    return `${hours}h ${remainingMinutes}m`
  }
  return `${minutes}m`
}

// 格式化时间
const formatTime = (time: string) => {
  if (!time) return ''
  return new Date(time).toLocaleString('zh-CN', {
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
    hour: '2-digit',
    minute: '2-digit',
    second: '2-digit'
  })
}

// 获取当前用户名
const getCurrentUsername = () => {
  return JSON.parse(localStorage.user)?.userName;
}

// 事件处理
const handleDateChange = () => {
  pagination.page = 1
  handleSearch()
}

const handleFilterChange = () => {
  clearTimeout((window as any).filterTimer)
  ;(window as any).filterTimer = setTimeout(() => {
    pagination.page = 1
    handleSearch()
  }, 300)
}

const handleSearch = () => {
  pagination.page = 1
  saveQueryParams()
  loadData()
}

const handleReset = () => {
  dateRange.value = null
  taskStatusFilter.value = ''
  typeFilter.value = ''
  agvFilter.value = ''
  searchKeyword.value = ''
  podIdFilter.value = ''
  locationFilter.value = ''
  showAdvancedSearch.value = false
  handleAdvancedReset()
  sortConfig.prop = ''
  sortConfig.order = ''
  pagination.page = 1
  selectedTaskId.value = ''
  selectedRows.value = []
  localStorage.removeItem('taskMonitoringQueryParams')
  loadData()
}

const handleAdvancedSearch = () => {
  pagination.page = 1
  handleSearch()
}

const handleAdvancedReset = () => {
  Object.assign(advancedFilters, {
    creationTimeRange: null,
    completionTimeRange: null,
    minDuration: null,
    maxDuration: null,
    priority: '',
    exceptionType: ''
  })
}

const handleRefresh = () => {
  loadData()
  ElMessage.success('数据已刷新')
}

const handleAutoRefreshChange = (value: boolean) => {
  if (value) {
    startAutoRefresh()
  } else {
    stopAutoRefresh()
  }
}

const handleSortChange = ({ prop, order }: any) => {
  sortConfig.prop = prop
  sortConfig.order = order
  loadData()
}

const handleSizeChange = (size: number) => {
  pagination.pageSize = size
  pagination.page = 1
  saveQueryParams()
  loadData()
}

const handleCurrentChange = (page: number) => {
  pagination.page = page
  saveQueryParams()
  loadData()
}

// 行选择变化
const handleSelectionChange = (rows: Task[]) => {
  selectedRows.value = rows
  
  const taskIds: string[] = []
  rows.forEach(row => {
    if (row.TesTaskID && !taskIds.includes(row.TesTaskID)) {
      taskIds.push(row.TesTaskID)
    }
  })
  
  if (taskIds.length === 1) {
    selectedTaskId.value = taskIds[0]
    const selectedRow = rows.find(row => row.TesTaskID === taskIds[0])
    if (selectedRow) {
      selectedTaskInfo.value = {
        taskId: taskIds[0],
        containerNo: selectedRow.Podid,
        currentStatus: selectedRow.Statu,
        createTime: selectedRow.CreationTime
      }
    }
  } else {
    selectedTaskId.value = ''
    selectedTaskInfo.value = null
  }
}

const handleViewDetail = async (task: Task) => {
  currentTask.value = task
  detailActiveTab.value = 'basic'
  
  if (task.Podid) {
    loadApiLogs()
  }
  
  // NAN_T 2026-09-24: 加载同一 WMS 任务号下的所有关联任务
  loadRelatedTasks()
  
  detailVisible.value = true
}

// NAN_T 2026-09-24: 加载同一 WMS 任务号下的所有关联任务（详情弹窗"关联任务"页签）
const loadRelatedTasks = async () => {
  if (!currentTask.value) return
  relatedLoading.value = true
  try {
    const response = await taskApi.getRelatedTasks(currentTask.value.WmsTaskID || '', currentTask.value.WcsId)
    const data = response.data || []
    relatedTasks.value = data.map((item: any) => {
      const newObj: any = {}
      for (const key in item) {
        newObj[key.charAt(0).toUpperCase() + key.slice(1)] = item[key]
      }
      return newObj
    })
  } catch (error) {
    console.error('加载关联任务失败:', error)
    ElMessage.error('加载关联任务失败')
    relatedTasks.value = []
  } finally {
    relatedLoading.value = false
  }
}

// 加载API日志
const loadApiLogs = async () => {
  if (!currentTask.value || !currentTask.value.Podid) {
    ElMessage.warning('当前任务没有容器号，无法加载API日志')
    return
  }
  
  apiLogsLoading.value = true
  try {
    const params = {
      containerNo: currentTask.value.Podid,
      page: 1,
      pageSize: 20
    }
    const response = await faultApi.getresendwcsapilogList(params)
    apiLogs.value = response.data.list || []
  } catch (error) {
    console.error('加载API日志失败:', error)
    ElMessage.error('加载API日志失败')
    apiLogs.value = []
  } finally {
    apiLogsLoading.value = false
  }
}

// 查看日志详情
const handleViewLogDetail = (row: log) => {
  currentLog.value = row
  logDetailsContent.value = row.details || ''
  extractedJson.value = ''
  logDetailActiveTab.value = 'basic'
  
  if (row.details) {
    const { requestData } = parseDetails(row.details)
    if (requestData) {
      extractedJson.value = requestData
    }
  }
  
  logDetailVisible.value = true
}

// 复制日志详情
const copyLogDetails = async () => {
  try {
    await navigator.clipboard.writeText(logDetailsContent.value)
    ElMessage.success('内容已复制到剪贴板')
  } catch (err) {
    console.error('复制失败:', err)
    ElMessage.error('复制失败')
  }
}

// 格式化日志详情
const formatLogDetails = () => {
  try {
    const parsed = JSON.parse(logDetailsContent.value)
    logDetailsContent.value = JSON.stringify(parsed, null, 2)
    ElMessage.success('内容已格式化')
  } catch (e) {
    ElMessage.warning('内容不是有效的JSON格式')
  }
}

// 复制JSON
const copyJson = async () => {
  try {
    await navigator.clipboard.writeText(extractedJson.value)
    ElMessage.success('JSON已复制到剪贴板')
  } catch (err) {
    console.error('复制失败:', err)
    ElMessage.error('复制失败')
  }
}

// 重发API
const handleResendApi = (row: log) => {
  currentLog.value = row
  
  if (!row.details) {
    ElMessage.warning('该日志没有可重发的API信息')
    return
  }
  
  const { apiUrl, requestData } = parseDetails(row.details)
  
  if (!apiUrl || !requestData) {
    ElMessage.warning('无法解析API地址或请求参数')
    return
  }
  
  const userName = JSON.parse(localStorage.user)?.userName;
  
  resendForm.apiUrl = apiUrl
  resendForm.requestData = requestData
  resendVisible.value = true
}

// 从日志详情页重发
const handleResendFromLogDetail = () => {
  if (!currentLog.value) return
  
  const { apiUrl, requestData } = parseDetails(currentLog.value.details)
  
  if (!apiUrl || !requestData) {
    ElMessage.error('无法从日志详情中提取有效的API请求信息')
    return
  }
  
  const userName = JSON.parse(localStorage.user)?.userName;
  
  resendForm.apiUrl = apiUrl
  resendForm.requestData = requestData
  resendVisible.value = true
  logDetailVisible.value = false
}

// 确认重发
const confirmResend = async () => {
  if (!resendForm.apiUrl || !resendForm.requestData) {
    ElMessage.warning('API地址或请求参数不能为空')
    return
  }
  
  try {
    resendLoading.value = true
    
    let requestParams
    try {
      requestParams = JSON.parse(resendForm.requestData)
    } catch (e) {
      ElMessage.error('请求参数格式错误')
      return
    }
    
    const userName = JSON.parse(localStorage.user)?.userName;
    
    const response = await faultApi.resendApi({
      apiUrl: resendForm.apiUrl,
      requestData: requestParams,
      userid: userName,
    })
    
    if (response.code === 200) {
      ElMessage.success('API重发成功')
      resendVisible.value = false
    } else {
      ElMessage.error(`重发失败: ${response.message}`)
    }
  } catch (error) {
    console.error('重发API失败:', error)
    ElMessage.error('重发API失败')
  } finally {
    resendLoading.value = false
  }
}

// 强制完成任务
const handleForceComplete = async () => {
  if (!currentTask.value) return

  try {
    await ElMessageBox.confirm(
      `确定要强制完成任务 "${currentTask.value.WmsTaskID}" 吗？\n该操作将立即将任务状态置为完成，请谨慎操作！`,
      '强制完成任务确认',
      {
        confirmButtonText: '确定强制完成',
        cancelButtonText: '取消',
        type: 'warning',
        distinguishCancelAndClose: true
      }
    )

    forceCompleteLoading.value = true

    const response = await taskApi.forceUpdateTaskStatus({
      taskId: currentTask.value.TesTaskID,
      reason: '手动强制完成',
      userid: getCurrentUsername()
    })

    if (response.code === 200) {
      ElMessage.success('任务强制完成成功')
      detailVisible.value = false
      loadData()
    } else {
      ElMessage.error(`强制完成失败：${response.message || '未知错误'}`)
    }
  } catch (error: any) {
    if (error !== 'cancel') {
      console.error('强制完成任务失败:', error)
      ElMessage.error('强制完成任务失败，请稍后重试')
    }
  } finally {
    forceCompleteLoading.value = false
  }
}

const handleRetry = async (task: Task) => {
  try {
    retryLoading.value = true
    await ElMessageBox.confirm(`确定要重试任务 "${task.WmsTaskID}" 吗？`, '确认重试', {
      confirmButtonText: '确定',
      cancelButtonText: '取消',
      type: 'warning'
    })
    
    ElMessage.success('任务重试成功')
    loadData()
  } catch (error) {
    if (error !== 'cancel') {
      console.error('重试任务失败:', error)
      ElMessage.error('重试任务失败')
    }
  } finally {
    retryLoading.value = false
  }
}

const handleCancel = async (task: Task) => {
  try {
    cancelLoading.value = true
    await ElMessageBox.confirm(`确定要取消任务 "${task.WmsTaskID}" 吗？`, '确认取消', {
      confirmButtonText: '确定',
      cancelButtonText: '取消',
      type: 'warning'
    })
    
    ElMessage.success('任务取消成功')
    loadData()
  } catch (error) {
    if (error !== 'cancel') {
      console.error('取消任务失败:', error)
      ElMessage.error('取消任务失败')
    }
  } finally {
    cancelLoading.value = false
  }
}

const handleColumnSettings = () => {
  columnSettingsVisible.value = true
}

const saveColumnSettings = () => {
  localStorage.setItem('taskMonitoringVisibleColumns', JSON.stringify(visibleColumns.value))
  columnSettingsVisible.value = false
  ElMessage.success('列设置已保存')
}

// 从localStorage加载查询条件
const loadQueryParams = () => {
  const savedParams = localStorage.getItem('taskMonitoringQueryParams')
  if (savedParams) {
    try {
      const params = JSON.parse(savedParams)
      if (params.dateRange) {
        dateRange.value = [new Date(params.dateRange[0]), new Date(params.dateRange[1])]
      }
      taskStatusFilter.value = params.taskStatusFilter || ''
      typeFilter.value = params.typeFilter || ''
      agvFilter.value = params.agvFilter || ''
      searchKeyword.value = params.searchKeyword || ''
      podIdFilter.value = params.podIdFilter || ''
      locationFilter.value = params.locationFilter || ''
      pagination.page = params.page || 1
      pagination.pageSize = params.pageSize || 20
      
      const savedColumns = localStorage.getItem('taskMonitoringVisibleColumns')
      if (savedColumns) {
        // NAN_T 2026-09-24: 保留用户已保存的列，并补入新增的默认列（如 MoveStage），避免新列被旧配置隐藏
        const saved = JSON.parse(savedColumns) as string[]
        const defaultCols = ['TesTaskID', 'WmsTaskID', 'WmsTaskType', 'Statu', 'Priority', 'Podid', 'CurrentPosition', 'TargetLocation', 'MoveStage', 'ConveMessType', 'SubTaskCount', 'CreationTime']
        visibleColumns.value = [...new Set([...saved, ...defaultCols.filter(c => !saved.includes(c))])]
      }
    } catch (error) {
      console.error('加载查询参数失败:', error)
    }
  }
}

// 保存查询条件到localStorage
const saveQueryParams = () => {
  const params = {
    dateRange: dateRange.value ? [dateRange.value[0].toISOString(), dateRange.value[1].toISOString()] : null,
    taskStatusFilter: taskStatusFilter.value,
    typeFilter: typeFilter.value,
    agvFilter: agvFilter.value,
    searchKeyword: searchKeyword.value,
    podIdFilter: podIdFilter.value,
    locationFilter: locationFilter.value,
    page: pagination.page,
    pageSize: pagination.pageSize
  }
  localStorage.setItem('taskMonitoringQueryParams', JSON.stringify(params))
}

// 自动刷新
const startAutoRefresh = () => {
  if (refreshTimer) {
    clearInterval(refreshTimer)
  }
  
  refreshTimer = setInterval(() => {
    loadData()
  }, 5000)
}

const stopAutoRefresh = () => {
  if (refreshTimer) {
    clearInterval(refreshTimer)
    refreshTimer = null
  }
}

// 计算任务趋势
const calculateTaskTrend = () => {
  const currentData = {
    executing: executingTasks.value.length,
    completed: todayCompletedTasks.value,
    exception: exceptionTasks.value.length,
    efficiency: executionEfficiency.value
  }
  
  taskTrend.executing = currentData.executing - lastTaskData.executing
  taskTrend.completed = currentData.completed - lastTaskData.completed
  taskTrend.exception = currentData.exception - lastTaskData.exception
  taskTrend.efficiency = currentData.efficiency - lastTaskData.efficiency
  
  lastTaskData = { ...currentData }
}

// 数据加载（✅ 增加优先级参数）
const loadData = async () => {
  loading.value = true
  try {
    const params = {
      page: pagination.page,
      pageSize: pagination.pageSize,
      startDate: dateRange.value?.[0]?.toISOString(),
      endDate: dateRange.value?.[1]?.toISOString(),
      type: typeFilter.value,
      keyword: searchKeyword.value,
      podId: podIdFilter.value,
      location: locationFilter.value,
      agvId: agvFilter.value,
      sortBy: sortConfig.prop,
      sortOrder: sortConfig.order,
      // ✅ 优先级筛选：将字符串转为数字
      priority: advancedFilters.priority ? parseInt(advancedFilters.priority) : null,
      minDuration: advancedFilters.minDuration,
      maxDuration: advancedFilters.maxDuration,
      exceptionType: advancedFilters.exceptionType,
      creationStartTime: advancedFilters.creationTimeRange?.[0]?.toISOString(),
      creationEndTime: advancedFilters.creationTimeRange?.[1]?.toISOString(),
      completionStartTime: advancedFilters.completionTimeRange?.[0]?.toISOString(),
      completionEndTime: advancedFilters.completionTimeRange?.[1]?.toISOString()
    }
    
    // 过滤空参数
    Object.keys(params).forEach(key => {
      if (params[key] === '' || params[key] === null || params[key] === undefined) {
        delete params[key]
      }
    })
    
    const response = await taskApi.getListALL(params)
    
    const convertKeysToUpperCase = (obj: any) => {
      const newObj: any = {}
      for (const key in obj) {
        // NAN_T 2026-10-28: 后端自增主键 id 是单字母小写，首字母大写变成 Id 会导致调用方 task.id 取不到（undefined → 0 → 后端查不到 id=0）
        if (key === 'id') {
          newObj.id = obj.id
          continue
        }
        const newKey = key.charAt(0).toUpperCase() + key.slice(1)
        newObj[newKey] = obj[key]
      }
      return newObj
    }

    taskList.value = (response.data.list || []).map(convertKeysToUpperCase)
    pagination.total = response.data.total
    
    calculateTaskTrend()
  } catch (error) {
    console.error('加载数据失败:', error)
    ElMessage.error('加载数据失败')
  } finally {
    loading.value = false
  }
}

onMounted(() => {
  loadQueryParams()

  if (!dateRange.value) {
    const start = new Date()
    start.setHours(0, 0, 0, 0)
    const end = new Date()
    end.setHours(23, 59, 59, 999)
    dateRange.value = [start, end]
  }

  // NAN_T 2026-10-09: 加载站点映射，用于把 TES 站点转成 WMS 站点名称展示
  loadStationNames()
  // NAN_T 2026-10-14: 加载货位映射，站点映射不到时用 WMS 货位地址展示
  loadStorageNames()

  loadData()
  
  lastTaskData = {
    executing: executingTasks.value.length,
    completed: todayCompletedTasks.value,
    exception: exceptionTasks.value.length,
    efficiency: executionEfficiency.value
  }
  
  if (autoRefresh.value) {
    startAutoRefresh()
  }
})

onUnmounted(() => {
  stopAutoRefresh()
})
</script>

<style scoped>
/* 样式保持不变（与原来相同） */
.task-monitoring {
  padding: 0;
}

.toolbar {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 20px;
  padding: 16px;
  background: #f8f9fa;
  border-radius: 8px;
}

.toolbar-left {
  display: flex;
  align-items: center;
  gap: 12px;
  flex-wrap: wrap;
}

.toolbar-right {
  display: flex;
  gap: 8px;
  align-items: center;
}

.advanced-search {
  margin-bottom: 20px;
}

.search-result-info {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 16px;
  padding: 0 8px;
}

.quick-stats {
  display: flex;
  gap: 16px;
}

.overview-cards {
  margin-bottom: 20px;
}

.overview-item {
  display: flex;
  align-items: center;
  padding: 20px;
}

.overview-icon {
  width: 60px;
  height: 60px;
  border-radius: 50%;
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 24px;
  color: white;
  margin-right: 16px;
}

.overview-icon.executing {
  background: #1890ff;
}

.overview-icon.completed {
  background: #52c41a;
}

.overview-icon.exception {
  background: #ff4d4f;
}

.overview-icon.efficiency {
  background: #722ed1;
}

.overview-content {
  flex: 1;
}

.overview-title {
  font-size: 14px;
  color: #666;
  margin-bottom: 4px;
}

.overview-value {
  font-size: 24px;
  font-weight: bold;
  color: #333;
  margin-bottom: 4px;
}

.overview-trend {
  display: flex;
  align-items: center;
  gap: 4px;
  font-size: 12px;
}

.trend-up {
  color: #ff4d4f;
}

.trend-down {
  color: #52c41a;
}

.trend-neutral {
  color: #999;
}

.pagination-container {
  display: flex;
  justify-content: center;
  margin-top: 20px;
}

.detail-tabs {
  min-height: 400px;
}

.loading-container {
  display: flex;
  justify-content: center;
  align-items: center;
  height: 200px;
  gap: 10px;
  color: #666;
}

.log-filter {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 15px;
  padding: 10px;
  background: #f8f9fa;
  border-radius: 4px;
}

.api-logs-list {
  max-height: 400px;
  overflow-y: auto;
}

.log-detail-dialog {
  max-height: 90vh;
}

.log-detail {
  padding: 0;
}

.basic-info-grid {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 16px;
  padding: 16px 0;
}

.info-item {
  display: flex;
  align-items: flex-start;
  gap: 8px;
}

.info-item label {
  font-weight: 500;
  color: #606266;
  min-width: 100px;
  text-align: right;
  line-height: 32px;
}

.info-item span {
  line-height: 32px;
  word-break: break-all;
}

.info-item.full-width {
  grid-column: 1 / -1;
}

.content-actions {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 16px;
  padding: 0 8px;
}

.details-editor,
.json-editor {
  padding: 0 8px;
}

.details-textarea,
.json-textarea {
  font-family: 'Monaco', 'Menlo', 'Ubuntu Mono', monospace;
  font-size: 13px;
  line-height: 1.5;
}

.auto-wrap-content {
  white-space: pre-wrap;
  word-break: break-word;
  word-wrap: break-word;
  line-height: 1.5;
  padding: 8px 12px;
  background: #f8f9fa;
  border-radius: 4px;
  border: 1px solid #e9ecef;
  margin-top: 4px;
}

.resend-dialog .dialog-footer {
  display: flex;
  justify-content: flex-end;
  margin-top: 20px;
  gap: 10px;
}

.dialog-footer {
  display: flex;
  justify-content: flex-end;
  gap: 10px;
}

@media (max-width: 1200px) {
  .toolbar {
    flex-direction: column;
    gap: 16px;
  }
  
  .toolbar-left {
    width: 100%;
  }
  
  .toolbar-right {
    width: 100%;
    justify-content: flex-end;
  }
  
  .search-result-info {
    flex-direction: column;
    align-items: flex-start;
    gap: 8px;
  }
  
  .basic-info-grid {
    grid-template-columns: 1fr;
  }
}

@media (max-width: 768px) {
  .toolbar-left {
    flex-direction: column;
    align-items: stretch;
  }
  
  .toolbar-left > * {
    width: 100% !important;
  }
  
  .quick-stats {
    flex-wrap: wrap;
  }
}
</style>