<template>
  <div class="wms-task-manage">
    <!-- 工具栏 -->
    <div class="toolbar">
      <div class="toolbar-left">
        <el-input
          v-model="searchForm.palno"
          placeholder="托盘号"
          style="width: 150px"
          clearable
          @clear="handleSearch"
        />
        <el-input
          v-model="searchForm.fromLocation"
          placeholder="起始地"
          style="width: 150px"
          clearable
          @clear="handleSearch"
        />
        <el-input
          v-model="searchForm.toLocation"
          placeholder="目的地"
          style="width: 150px"
          clearable
          @clear="handleSearch"
        />
        <el-select
          v-model="searchForm.taskType"
          placeholder="任务类型"
          style="width: 120px"
          clearable
          @change="handleSearch"
        >
          <el-option label="入库任务" value="01" />
          <el-option label="出库任务" value="05" />
        </el-select>
        <el-select
          v-model="searchForm.ifPicking"
          placeholder="作业方式"
          style="width: 120px"
          clearable
          @change="handleSearch"
        >
          <el-option label="整盘" value="0" />
          <el-option label="拣选" value="1" />
        </el-select>
        <el-button type="primary" @click="handleSearch">
          <el-icon><Search /></el-icon> 查询
        </el-button>
        <el-button @click="handleReset">
          <el-icon><Refresh /></el-icon> 重置
        </el-button>
      </div>
      <div class="toolbar-right">
        <el-button @click="loadTaskList">
          <el-icon><Refresh /></el-icon> 刷新
        </el-button>
      </div>
    </div>

    <!-- 数据表格 -->
    <el-card>
      <template #header>
        <span>WMS 任务下发列表</span>
        <span style="margin-left: 16px; font-size: 12px; color: #909399">
          （共 {{ pagination.total }} 条）
        </span>
      </template>

      <el-table
        v-loading="loading"
        :data="taskList"
        border
        stripe
        style="width: 100%"
      >
        <el-table-column prop="wmsId" label="WMS流水号" width="180" />
        <el-table-column prop="wcsId" label="WCS流水号" width="180" />
        <el-table-column prop="palno" label="托盘号" width="150" />
        <el-table-column prop="fromLocation" label="起始地" width="150" />
        <el-table-column prop="toLocation" label="目的地" width="150" />
        <el-table-column prop="ifPicking" label="作业方式" width="100">
          <template #default="{ row }">
            <el-tag :type="row.ifPicking === '0' ? 'info' : 'warning'">
              {{ row.ifPicking === '0' ? '整盘' : '拣选' }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="num" label="优先级" width="140" sortable>
          <template #default="{ row }">
            <span class="priority-value">{{ row.num }}</span>
            <el-button
              link
              type="primary"
              size="small"
              @click="openPriorityDialog(row)"
            >
              <el-icon><Edit /></el-icon> 修改
            </el-button>
          </template>
        </el-table-column>
        <el-table-column prop="taskType" label="任务类型" width="120">
          <template #default="{ row }">
            <el-tag :type="row.taskType === '01' ? 'success' : 'danger'">
              {{ row.taskType === '01' ? '入库' : '出库' }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column label="操作" width="100" fixed="right">
          <template #default="{ row }">
            <el-button link type="primary" size="small" @click="viewDetail(row)">
              详情
            </el-button>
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

    <!-- 修改优先级对话框 -->
    <el-dialog
      v-model="priorityDialog.visible"
      title="修改优先级"
      width="500px"
      @close="closePriorityDialog"
    >
      <el-form :model="priorityForm" label-width="100px">
        <el-form-item label="任务ID">
          <span>{{ priorityForm.wmsId }}</span>
        </el-form-item>
        <el-form-item label="托盘号">
          <span>{{ priorityForm.palno }}</span>
        </el-form-item>
        <el-form-item label="当前优先级">
          <span>{{ priorityForm.oldNum }}</span>
        </el-form-item>
        <el-form-item label="新优先级" required>
          <el-input-number
            v-model="priorityForm.newNum"
            :min="0"
            :max="999"
            controls-position="right"
            placeholder="整数，越大越优先"
          />
          <div class="form-tip">数字越大优先级越高（整数）</div>
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="priorityDialog.visible = false">取消</el-button>
        <el-button type="primary" :loading="prioritySaving" @click="confirmUpdatePriority">
          确认修改
        </el-button>
      </template>
    </el-dialog>

    <!-- 任务详情对话框 -->
    <el-dialog v-model="detailVisible" title="任务详情" width="600px">
      <el-descriptions :column="1" border v-if="currentTask">
        <el-descriptions-item label="WMS流水号">{{ currentTask.wmsId }}</el-descriptions-item>
        <el-descriptions-item label="WCS流水号">{{ currentTask.wcsId }}</el-descriptions-item>
        <el-descriptions-item label="托盘号">{{ currentTask.palno }}</el-descriptions-item>
        <el-descriptions-item label="起始地">{{ currentTask.fromLocation }}</el-descriptions-item>
        <el-descriptions-item label="目的地">{{ currentTask.toLocation }}</el-descriptions-item>
        <el-descriptions-item label="作业方式">
          {{ currentTask.ifPicking === '0' ? '整盘' : '拣选' }}
        </el-descriptions-item>
        <el-descriptions-item label="优先级">{{ currentTask.num }}</el-descriptions-item>
        <el-descriptions-item label="任务类型">
          {{ currentTask.taskType === '01' ? '入库' : '出库' }}
        </el-descriptions-item>
      </el-descriptions>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, onMounted } from 'vue'
import { ElMessage } from 'element-plus'
import { Search, Refresh, Edit } from '@element-plus/icons-vue'
import { wmsTaskDisApi } from '@/api'   // 导入我们新增的 API
import type { WmsTaskDis } from '@/types'  // nan_T 2026-09-23: 使用 model 层统一定义，避免本地重复

const searchForm = reactive({
  palno: '',
  fromLocation: '',
  toLocation: '',
  taskType: '',
  ifPicking: ''
})

const taskList = ref<WmsTaskDis[]>([])
const loading = ref(false)
const pagination = reactive({
  page: 1,
  pageSize: 20,
  total: 0
})

const priorityDialog = reactive({
  visible: false,
  currentRow: null as WmsTaskDis | null
})
const priorityForm = reactive({
  wmsId: '',
  palno: '',
  oldNum: '',
  newNum: 0
})
const prioritySaving = ref(false)

const detailVisible = ref(false)
const currentTask = ref<WmsTaskDis | null>(null)

// ---------- 真实 API 调用 ----------
const loadTaskList = async () => {
  loading.value = true
  try {
    const params = {
      page: pagination.page,
      pageSize: pagination.pageSize,
      palno: searchForm.palno || undefined,
      fromLocation: searchForm.fromLocation || undefined,
      toLocation: searchForm.toLocation || undefined,
      taskType: searchForm.taskType || undefined,
      ifPicking: searchForm.ifPicking || undefined
    }
    const res = await wmsTaskDisApi.getList(params)
    // 根据实际后端返回结构调整，假设 res.code === 200 且数据在 res.data.list 和 res.data.total
    if (res.code === 200) {
      taskList.value = res.data.list
      pagination.total = res.data.total
    } else {
      ElMessage.error(res.message || '获取任务列表失败')
    }
  } catch (error: any) {
    console.error('加载任务列表失败', error)
    ElMessage.error(error.message || '网络请求失败')
  } finally {
    loading.value = false
  }
}

const updatePriority = async (wmsId: string, newPriority: number) => {
  const res = await wmsTaskDisApi.updatePriority({ wmsId, priority: newPriority })
  return res
}

const handleSearch = () => {
  pagination.page = 1
  loadTaskList()
}

const handleReset = () => {
  searchForm.palno = ''
  searchForm.fromLocation = ''
  searchForm.toLocation = ''
  searchForm.taskType = ''
  searchForm.ifPicking = ''
  handleSearch()
}

const handleSizeChange = (size: number) => {
  pagination.pageSize = size
  loadTaskList()
}

const handleCurrentChange = (page: number) => {
  pagination.page = page
  loadTaskList()
}

const openPriorityDialog = (row: WmsTaskDis) => {
  priorityDialog.currentRow = row
  priorityForm.wmsId = row.wmsId
  priorityForm.palno = row.palno
  priorityForm.oldNum = row.num
  priorityForm.newNum = parseInt(row.num, 10) || 0
  priorityDialog.visible = true
}

const closePriorityDialog = () => {
  priorityDialog.currentRow = null
  priorityForm.wmsId = ''
  priorityForm.palno = ''
  priorityForm.oldNum = ''
  priorityForm.newNum = 0
}

const confirmUpdatePriority = async () => {
  if (priorityForm.newNum === undefined || priorityForm.newNum === null) {
    ElMessage.warning('请输入新的优先级')
    return
  }
  if (!/^\d+$/.test(String(priorityForm.newNum))) {
    ElMessage.warning('优先级必须是整数')
    return
  }
  if (priorityForm.newNum.toString() === priorityForm.oldNum) {
    ElMessage.info('优先级未发生变化')
    priorityDialog.visible = false
    return
  }

  prioritySaving.value = true
  try {
    const res = await updatePriority(priorityForm.wmsId, priorityForm.newNum)
    if (res.code === 200) {
      ElMessage.success('优先级修改成功')
      priorityDialog.visible = false
      await loadTaskList()
    } else {
      ElMessage.error(res.message || '修改失败')
    }
  } catch (error: any) {
    console.error('修改优先级失败', error)
    ElMessage.error(error.message || '网络请求失败')
  } finally {
    prioritySaving.value = false
  }
}

const viewDetail = (row: WmsTaskDis) => {
  currentTask.value = row
  detailVisible.value = true
}

onMounted(() => {
  loadTaskList()
})
</script>

<style scoped>
/* 样式与之前相同，这里省略，实际使用时请复制之前的样式 */
.wms-task-manage { padding: 20px; background-color: #f5f7fa; min-height: 100vh; }
.toolbar { display: flex; justify-content: space-between; align-items: center; margin-bottom: 20px; padding: 16px; background: #fff; border-radius: 8px; box-shadow: 0 2px 4px rgba(0,0,0,0.05); }
.toolbar-left { display: flex; align-items: center; gap: 12px; flex-wrap: wrap; }
.toolbar-right { display: flex; gap: 8px; align-items: center; }
.pagination-container { display: flex; justify-content: center; margin-top: 20px; }
.priority-value { display: inline-block; margin-right: 8px; font-weight: 500; background: #f4f4f5; padding: 2px 8px; border-radius: 4px; font-size: 13px; }
.form-tip { font-size: 12px; color: #909399; margin-top: 4px; }
</style>