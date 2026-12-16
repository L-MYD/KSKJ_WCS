<template>
  <div class="fault-management">
    <h1>PLC日志管理</h1>
    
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
          @change="handleDateChange"
        />
        <el-select
          v-model="searchForm.level"
          placeholder="级别筛选"
          style="width: 120px;"
          clearable
          @change="handleSearch"
        >
          <!-- nan_T 2026-09-23: 级别对齐后端 AddWebLog 实际写入大写值 -->
          <el-option label="调试" value="DEBUG" />
          <el-option label="信息" value="INFO" />
          <el-option label="警告" value="WARN" />
          <el-option label="错误" value="ERROR" />
          <el-option label="严重" value="FATAL" />
        </el-select>
        <!-- 添加容器号模糊查询 -->
        <el-input
          v-model="searchForm.containerNo"
          placeholder="容器号模糊查询"
          style="width: 180px;"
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
          搜索
        </el-button>
        <el-button @click="handleReset">
          <el-icon><Refresh /></el-icon>
          重置
        </el-button>
      </div>
      <div class="toolbar-right">
        <el-button @click="handleRefresh">
          <el-icon><Refresh /></el-icon>
          刷新
        </el-button>
      </div>
    </div>

    <!-- 故障列表 -->
    <el-card>
      <el-table
        :data="faultList"
        v-loading="loading"
        stripe
        style="width: 100%"
      >
        <!-- nan_T 2026-09-23: 字段名对齐 log 接口小写 -->
        <el-table-column prop="id" label="日志ID" width="150" />
        <el-table-column prop="logType" label="日志类型" width="150" />
        <el-table-column prop="userType" label="使用者类型:" width="100">
          <template #default="{ row }">
            <el-tag>{{ getTypeText(row.userType) }}</el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="level" label="级别" width="100">
          <template #default="{ row }">
            <el-tag :type="getLevelType(row.level)">
              {{ getLevelText(row.level) }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="message" label="日志内容" min-width="200" show-overflow-tooltip />
        <el-table-column prop="module" label="模块名称" min-width="200" show-overflow-tooltip />
        <el-table-column prop="operation" label="操作描述" min-width="200" show-overflow-tooltip />
        <el-table-column prop="details" label="详细内容" min-width="200" show-overflow-tooltip>
          <template #default="{ row }">
            <div class="details-cell">
              <div class="details-text">{{ formatDetails(row.details) }}</div>
              <div v-if="hasJsonData(row.details)" class="json-indicator">
                <el-tag size="small" type="success">可重发</el-tag>
              </div>
              <div v-if="hasContainerNo(row.details)" class="container-indicator">
                <el-tag size="small" type="info">含容器号</el-tag>
              </div>
            </div>
          </template>
        </el-table-column>
        <el-table-column prop="userId" label="操作人员ID" min-width="200" show-overflow-tooltip />
        <el-table-column prop="ipAddress" label="IP地址" min-width="200" show-overflow-tooltip />
        <el-table-column prop="createTime" label="创建时间" min-width="200" show-overflow-tooltip />
        <el-table-column label="操作" width="200" fixed="right">
          <template #default="{ row }">
            <el-button 
              type="text" 
              size="small" 
              @click="handleView(row)"
            >
              查看
            </el-button>
            <el-button 
              type="text" 
              size="small" 
              @click="handleResend(row)"
              :disabled="!canResend(row)"
              :loading="resendingId === String(row.id)"
            >
              重发
            </el-button>
          </template>
        </el-table-column>
      </el-table>

      <!-- 分页 -->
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

    <!-- 故障详情对话框 -->
    <el-dialog
      v-model="detailVisible"
      :title="detailDialogTitle"
      width="900px"
      class="log-detail-dialog"
    >
      <div v-if="currentFault" class="fault-detail">
        <el-tabs v-model="activeTab" class="detail-tabs">
          <!-- 基本信息标签页 -->
          <el-tab-pane label="基本信息" name="basic">
            <div class="basic-info-grid">
              <div class="info-item">
                <label>日志ID：</label>
                <span>{{ currentFault.id }}</span>
              </div>
              <div class="info-item">
                <label>日志类型：</label>
                <span>{{ currentFault.logType }}</span>
              </div>
              <div class="info-item">
                <label>使用者类型：</label>
                <el-tag>{{ getTypeText(currentFault.userType) }}</el-tag>
              </div>
              <div class="info-item">
                <label>级别：</label>
                <el-tag :type="getLevelType(currentFault.level)">
                  {{ getLevelText(currentFault.level) }}
                </el-tag>
              </div>
              <div class="info-item full-width">
                <label>日志内容：</label>
                <div class="auto-wrap-content">{{ currentFault.message }}</div>
              </div>
              <div class="info-item full-width">
                <label>模块名称：</label>
                <span>{{ currentFault.module }}</span>
              </div>
              <div class="info-item full-width">
                <label>操作描述：</label>
                <span>{{ currentFault.operation }}</span>
              </div>
              <div class="info-item">
                <label>操作人员ID：</label>
                <span>{{ currentFault.userId }}</span>
              </div>
              <div class="info-item">
                <label>IP地址：</label>
                <span>{{ currentFault.ipAddress }}</span>
              </div>
              <div class="info-item">
                <label>创建时间：</label>
                <span>{{ formatDateTime(currentFault.createTime) }}</span>
              </div>
            </div>
          </el-tab-pane>

          <!-- 详细内容标签页 -->
          <el-tab-pane label="详细内容" name="details">
            <div class="details-content">
              <div class="content-actions">
                <el-button 
                  type="primary" 
                  size="small" 
                  @click="copyDetails"
                >
                  复制内容
                </el-button>
                <el-button 
                  type="success" 
                  size="small" 
                  @click="formatDetailsContent"
                >
                  格式化
                </el-button>
              </div>
              <div class="details-editor">
                <el-input
                  v-model="detailsContent"
                  type="textarea"
                  :rows="20"
                  readonly
                  resize="none"
                  class="details-textarea"
                />
              </div>
            </div>
          </el-tab-pane>

          <!-- JSON数据标签页 -->
          <el-tab-pane label="JSON数据" name="json" v-if="extractedJson">
            <div class="json-content">
              <div class="content-actions">
                <el-button 
                  type="primary" 
                  size="small" 
                  @click="copyJson"
                >
                  复制JSON
                </el-button>
                <el-button 
                  type="primary" 
                  @click="handleResendFromDetail"
                  :loading="resendingId === String(currentFault.id)"
                >
                  重发此指令
                </el-button>
              </div>
              <div class="json-editor">
                <el-input
                  v-model="extractedJson"
                  type="textarea"
                  :rows="15"
                  readonly
                  resize="none"
                  class="json-textarea"
                />
              </div>
            </div>
          </el-tab-pane>

          <!-- 容器号信息标签页 -->
          <el-tab-pane label="容器号信息" name="container" v-if="hasContainerInfo">
            <div class="container-info">
              <div class="content-actions">
                <el-button 
                  type="primary" 
                  size="small" 
                  @click="copyContainerInfo"
                >
                  复制容器号
                </el-button>
              </div>
              <div class="container-list">
                <el-table :data="containerList" border stripe size="small">
                  <el-table-column prop="containerNo" label="容器号" min-width="200" />
                  <el-table-column prop="field" label="所在字段" width="120" />
                  <el-table-column label="操作" width="100">
                    <template #default="{ row }">
                      <el-button 
                        type="text" 
                        size="small" 
                        @click="searchByContainerNo(row.containerNo)"
                      >
                        搜索同类
                      </el-button>
                    </template>
                  </el-table-column>
                </el-table>
              </div>
            </div>
          </el-tab-pane>
        </el-tabs>
        
        <!-- 如果没有提取到JSON数据 -->
        <div v-if="!extractedJson && activeTab !== 'details' && activeTab !== 'container'" 
             class="no-data-tip">
          <el-icon><InfoFilled /></el-icon>
          <span>未检测到可重发的JSON数据</span>
        </div>
      </div>
    </el-dialog>

    <!-- 重发确认对话框 -->
    <el-dialog
      v-model="resendConfirmVisible"
      title="确认重发"
      width="500px"
    >
      <div v-if="currentResendData">
        <p>确定要重发以下指令吗？</p>
        <div class="json-preview">
          <pre>{{ JSON.stringify(currentResendData, null, 2) }}</pre>
        </div>
      </div>
      <template #footer>
        <el-button @click="resendConfirmVisible = false">取消</el-button>
        <el-button type="primary" @click="confirmResend" :loading="resending">确定重发</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted, reactive, computed } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import { InfoFilled } from '@element-plus/icons-vue'
import { faultApi } from '@/api'
import type { log } from '@/types'

const dateRange = ref<[Date, Date] | null>(null)

// 响应式数据
const loading = ref(false)
const faultList = ref<log[]>([])
const detailVisible = ref(false)
const currentFault = ref<log | null>(null)
const resendConfirmVisible = ref(false)
const resending = ref(false)
const resendingId = ref<string | null>(null)
const activeTab = ref('basic')
const detailsContent = ref('')
const containerList = ref<{containerNo: string, field: string}[]>([])
const extractedJson = ref<string>('')

// 重发相关数据
const currentResendData = ref<any>(null)

// 搜索表单
const searchForm = reactive({
  keyword: '',
  level: '',
  status: '',
  containerNo: '' // 添加容器号搜索字段
})

// 分页
const pagination = reactive({
  page: 1,
  pageSize: 10,
  total: 0
})

// 计算属性
const detailDialogTitle = computed(() => {
  return currentFault.value ? `日志详情 - ${currentFault.value.id}` : '日志详情'
})

const hasContainerInfo = computed(() => {
  return containerList.value.length > 0
})

// 工具函数
const getTypeText = (type: string) => {
  const map: Record<string, string> = {
    agv: 'AGV故障',
    charging: '充电故障',
    system: '系统故障',
    network: '网络故障'
  }
  return map[type] || type
}

// nan_T 2026-09-23: 级别键对齐后端 AddWebLog 实际写入大写值，兼容旧小写数据
// nan_T 2026-12-16: 后端接口日志/PLC 日志实际写 Info/Error（首字母大写），补上对应键值
const getLevelText = (level: string) => {
  const map: Record<string, string> = {
    DEBUG: '调试', INFO: '信息', WARN: '警告', ERROR: '错误', FATAL: '严重',
    Info: '信息', Warn: '警告', Error: '错误', Fatal: '严重',
    info: '信息', warning: '警告', error: '错误', critical: '严重'
  }
  return map[level] || level
}

const getLevelType = (level: string) => {
  const map: Record<string, string> = {
    DEBUG: 'info', INFO: 'info', WARN: 'warning', ERROR: 'danger', FATAL: 'danger',
    Info: 'info', Warn: 'warning', Error: 'danger', Fatal: 'danger',
    info: 'info', warning: 'warning', error: 'danger', critical: 'danger'
  }
  return map[level] || 'info'
}

// 格式化日期时间
const formatDateTime = (dateTime: string) => {
  if (!dateTime) return ''
  try {
    return new Date(dateTime).toLocaleString('zh-CN', {
      year: 'numeric',
      month: '2-digit',
      day: '2-digit',
      hour: '2-digit',
      minute: '2-digit',
      second: '2-digit'
    })
  } catch (e) {
    return dateTime
  }
}

// 格式化Details显示
const formatDetails = (details: string) => {
  if (!details) return ''
  // 截断过长的内容
  return details.length > 100 ? details.substring(0, 100) + '...' : details
}

// 检查是否包含JSON数据
const hasJsonData = (details: string) => {
  // nan_T 2026-09-23: 字段对齐 log 接口小写 details
  return canResend({ details } as log)
}

// 检查是否包含容器号
const hasContainerNo = (details: string) => {
  return extractContainerNos(details).length > 0
}

// 提取容器号
const extractContainerNos = (details: string) => {
  const containerNos: {containerNo: string, field: string}[] = []
  if (!details) return containerNos
  
  // 常见容器号字段模式
  const patterns = [
    { regex: /"containerNo"\s*:\s*"([^"]+)"/g, field: 'containerNo' },
    { regex: /"containerNo"\s*:\s*'([^']+)'/g, field: 'containerNo' },
    { regex: /"container"\s*:\s*"([^"]+)"/g, field: 'container' },
    { regex: /"ContainerNo"\s*:\s*"([^"]+)"/g, field: 'ContainerNo' },
    { regex: /containerNo[=:]\s*([^\s,&]+)/g, field: 'containerNo' },
    { regex: /容器号[：:]\s*([^\s]+)/g, field: '容器号' },
    // PLC特定格式
    { regex: /Container\s*[=:]\s*([^\s,]+)/g, field: 'Container' },
    { regex: /CONTAINER\s*[=:]\s*([^\s,]+)/g, field: 'CONTAINER' },
  ]
  
  patterns.forEach(pattern => {
    const matches = details.matchAll(pattern.regex)
    for (const match of matches) {
      if (match[1] && match[1].length > 0) {
        containerNos.push({
          containerNo: match[1],
          field: pattern.field
        })
      }
    }
  })
  
  return containerNos
}

// 检查是否可以重发
const canResend = (row: log) => {
  // nan_T 2026-09-23: 字段对齐 log 接口小写 details
  if (!row.details) return false

  // 尝试从Details中提取JSON
  try {
    const jsonData = extractJsonFromDetails(row.details)
    return jsonData !== null && Object.keys(jsonData).length > 0
  } catch (error) {
    console.log('JSON提取失败:', error)
    return false
  }
}

// 从Details字段中提取JSON数据 - 改进版本
const extractJsonFromDetails = (details: string) => {
  if (!details) return null
  
  console.log('开始提取JSON，原始内容:', details)
  
  // 方法1: 尝试直接解析整个Details
  try {
    const parsed = JSON.parse(details)
    console.log('方法1成功 - 直接解析:', parsed)
    return parsed
  } catch (e) {
    console.log('方法1失败 - 直接解析失败')
  }
  
  // 方法2: 尝试查找 json: {...} 格式
  try {
    // 更灵活的正则表达式，匹配 json: 后面的JSON对象
    const jsonMatch = details.match(/(?:json|JSON|Json)\s*:\s*(\{[^}]+\})/i)
    if (jsonMatch && jsonMatch[1]) {
      const jsonStr = jsonMatch[1]
      const parsed = JSON.parse(jsonStr)
      console.log('方法2成功 - 提取json:格式:', parsed)
      return parsed
    }
  } catch (e) {
    console.log('方法2失败 - json:格式解析失败')
  }
  
  // 方法3: 尝试查找完整的JSON对象（包含嵌套）
  try {
    // 查找最外层的完整JSON对象
    let braceCount = 0
    let startIndex = -1
    let endIndex = -1
    
    for (let i = 0; i < details.length; i++) {
      if (details[i] === '{') {
        if (braceCount === 0) {
          startIndex = i
        }
        braceCount++
      } else if (details[i] === '}') {
        braceCount--
        if (braceCount === 0 && startIndex !== -1) {
          endIndex = i
          break
        }
      }
    }
    
    if (startIndex !== -1 && endIndex !== -1) {
      const jsonStr = details.substring(startIndex, endIndex + 1)
      const parsed = JSON.parse(jsonStr)
      console.log('方法3成功 - 提取完整JSON对象:', parsed)
      return parsed
    }
  } catch (e) {
    console.log('方法3失败 - 完整JSON对象解析失败')
  }
  
  // 方法4: 尝试查找 Response 或 response 字段中的JSON
  try {
    const responseMatch = details.match(/(?:Response|response)\s*:\s*(\{[^}]+\})/i)
    if (responseMatch && responseMatch[1]) {
      const jsonStr = responseMatch[1]
      const parsed = JSON.parse(jsonStr)
      console.log('方法4成功 - 提取Response格式:', parsed)
      return parsed
    }
  } catch (e) {
    console.log('方法4失败 - Response格式解析失败')
  }
  
  // 方法5: 尝试查找任何看起来像JSON对象的内容
  try {
    // 查找简单的 {key: value} 格式
    const simpleJsonMatch = details.match(/\{\s*[\w"]+\s*:\s*[^}]+\s*\}/)
    if (simpleJsonMatch) {
      // 尝试修复常见的JSON格式问题
      let jsonStr = simpleJsonMatch[0]
        .replace(/(\w+):/g, '"$1":') // 给key加引号
        .replace(/'/g, '"') // 单引号转双引号
      
      const parsed = JSON.parse(jsonStr)
      console.log('方法5成功 - 提取简单JSON格式:', parsed)
      return parsed
    }
  } catch (e) {
    console.log('方法5失败 - 简单JSON格式解析失败')
  }
  
  console.log('所有提取方法都失败')
  return null
}

// 数据加载
const loadData = async () => {
  loading.value = true
  try {
    const params = {
      startDate: dateRange.value?.[0]?.toISOString(),
      endDate: dateRange.value?.[1]?.toISOString(),
      page: pagination.page,
      pageSize: pagination.pageSize,
      level: searchForm.level,
      containerNo: searchForm.containerNo // 添加容器号参数
    }
    const response = await faultApi.getplclogList(params)
    faultList.value = response.data.list
    pagination.total = response.data.total
    
    // 调试：检查第一条数据是否可以重发
    if (faultList.value.length > 0) {
      console.log('第一条数据详情:', faultList.value[0])
      console.log('是否可以重发:', canResend(faultList.value[0]))
    }
  } catch (error) {
    console.error('加载故障列表失败:', error)
    ElMessage.error('加载数据失败')
  } finally {
    loading.value = false
  }
}

// 事件处理
const handleSearch = () => {
  pagination.page = 1
  loadData()
}

const handleReset = () => {
  searchForm.keyword = ''
  searchForm.level = ''
  searchForm.status = ''
  searchForm.containerNo = '' // 重置容器号
  pagination.page = 1
  loadData()
}

const handleDateChange = () => {
  handleSearch()
}

const handleRefresh = () => {
  loadData()
}

const handleView = (row: log) => {
  currentFault.value = row
  // nan_T 2026-09-23: 字段对齐 log 接口小写 details
  detailsContent.value = row.details || ''
  containerList.value = extractContainerNos(row.details || '')
  extractedJson.value = ''
  activeTab.value = 'basic'

  // 尝试提取JSON数据用于预览
  if (row.details) {
    const jsonData = extractJsonFromDetails(row.details)
    if (jsonData) {
      extractedJson.value = JSON.stringify(jsonData, null, 2)
    }
  }

  detailVisible.value = true
}

const handleResend = async (row: log) => {
  try {
    console.log('开始重发处理，日志ID:', row.id)
    // nan_T 2026-09-23: 字段对齐 log 接口小写 details
    console.log('Details内容:', row.details)

    // 从Details中提取JSON数据
    const jsonData = extractJsonFromDetails(row.details)
    console.log('提取的JSON数据:', jsonData)
    
    if (!jsonData) {
      ElMessage.error('无法从日志详情中提取有效的JSON数据')
      return
    }
    
    // 设置当前重发数据
    currentResendData.value = jsonData
    currentFault.value = row
    
    // 显示确认对话框
    resendConfirmVisible.value = true
    
  } catch (error) {
    console.error('提取重发数据失败:', error)
    ElMessage.error('提取重发数据失败: ' + (error as Error).message)
  }
}

const handleResendFromDetail = () => {
  if (!currentFault.value) return

  // nan_T 2026-09-23: 字段对齐 log 接口小写 details
  // 从当前查看的日志中提取JSON数据
  const jsonData = extractJsonFromDetails(currentFault.value.details)
  
  if (!jsonData) {
    ElMessage.error('无法从日志详情中提取有效的JSON数据')
    return
  }
  
  // 设置当前重发数据
  currentResendData.value = jsonData
  
  // 显示确认对话框
  resendConfirmVisible.value = true
  detailVisible.value = false
}

// 根据容器号搜索
const searchByContainerNo = (containerNo: string) => {
  searchForm.containerNo = containerNo
  handleSearch()
  detailVisible.value = false
}

// 复制功能
const copyDetails = async () => {
  try {
    await navigator.clipboard.writeText(detailsContent.value)
    ElMessage.success('内容已复制到剪贴板')
  } catch (err) {
    console.error('复制失败:', err)
    ElMessage.error('复制失败')
  }
}

const copyJson = async () => {
  try {
    await navigator.clipboard.writeText(extractedJson.value)
    ElMessage.success('JSON已复制到剪贴板')
  } catch (err) {
    console.error('复制失败:', err)
    ElMessage.error('复制失败')
  }
}

const copyContainerInfo = async () => {
  const containerText = containerList.value.map(item => 
    `${item.containerNo} (${item.field})`
  ).join('\n')
  
  try {
    await navigator.clipboard.writeText(containerText)
    ElMessage.success('容器号信息已复制到剪贴板')
  } catch (err) {
    console.error('复制失败:', err)
    ElMessage.error('复制失败')
  }
}

// 格式化详情内容
const formatDetailsContent = () => {
  try {
    // 尝试解析为JSON并格式化
    const parsed = JSON.parse(detailsContent.value)
    detailsContent.value = JSON.stringify(parsed, null, 2)
    ElMessage.success('内容已格式化')
  } catch (e) {
    // 如果不是JSON，尝试其他格式化方式
    ElMessage.warning('内容不是有效的JSON格式')
  }
}

const confirmResend = async () => {
  if (!currentResendData.value || !currentFault.value) return
  
  resending.value = true
  // 统一使用字符串
  resendingId.value = String(currentFault.value.id)

  currentResendData.value.userid=JSON.parse(localStorage.user)?.userName
  
  try {
    // 调用重发API
    // 这里需要根据实际的后端接口进行调整
    console.log('发送重发请求，数据:', currentResendData.value)
    
    // 假设有一个resendCommand的API方法
    const response = await faultApi.resendplcCommand(currentResendData.value)

    // nan_T 2026-09-23: ApiResponse 字段小写 code/message
    if (response.code === 200) {
      ElMessage.success('指令重发成功')
    } else {
      ElMessage.error(`指令重发失败: ${response.message}`)
    }
    
  } catch (error) {
    console.error('重发指令失败:', error)
    ElMessage.error('重发指令失败: ' + (error as Error).message)
  } finally {
    resending.value = false
    resendingId.value = null
    resendConfirmVisible.value = false
    currentResendData.value = null
  }
}

const handleSizeChange = (size: number) => {
  pagination.pageSize = size
  pagination.page = 1
  loadData()
}

const handleCurrentChange = (page: number) => {
  pagination.page = page
  loadData()
}

onMounted(() => {
  loadData()
})
</script>

<style scoped>
.fault-management {
  padding: 0;
}

.fault-management h1 {
  margin: 0 0 20px 0;
  color: #333;
  font-size: 24px;
  font-weight: 500;
}

.toolbar {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 20px;
}

.toolbar-left {
  display: flex;
  gap: 12px;
  align-items: center;
}

.toolbar-right {
  display: flex;
  gap: 12px;
}

.pagination-container {
  display: flex;
  justify-content: center;
  margin-top: 20px;
}

.log-detail-dialog {
  max-height: 90vh;
}

.fault-detail {
  padding: 0;
}

.detail-tabs {
  min-height: 500px;
}

/* 基本信息网格布局 */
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

/* 内容操作栏 */
.content-actions {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 16px;
  padding: 0 8px;
}

/* 编辑区域 */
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

/* 容器号列表 */
.container-list {
  padding: 0 8px;
}

/* 自动换行样式 */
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

/* 无数据提示 */
.no-data-tip {
  text-align: center;
  padding: 40px;
  color: #999;
  background: #fafafa;
  border-radius: 4px;
  margin: 20px;
}

.no-data-tip .el-icon {
  margin-right: 8px;
  font-size: 16px;
}

/* 表格中的指示器 */
.details-cell {
  display: flex;
  flex-direction: column;
  gap: 4px;
}

.details-text {
  word-break: break-all;
}

.json-indicator,
.container-indicator {
  display: flex;
  justify-content: flex-start;
}

.json-preview {
  background: #f5f7fa;
  border: 1px solid #e4e7ed;
  border-radius: 4px;
  padding: 12px;
  max-height: 300px;
  overflow-y: auto;
}

.json-preview pre {
  margin: 0;
  font-family: 'Monaco', 'Menlo', 'Ubuntu Mono', monospace;
  font-size: 12px;
  line-height: 1.5;
  color: #333;
}
</style>