<template>
  <div class="mock-test">
    <el-card>
      <template #header>
        <h2>Mock API 测试</h2>
      </template>
      
      <el-space direction="vertical" style="width: 100%;">
        <el-button type="primary" @click="runTests" :loading="testing">
          运行Mock API测试
        </el-button>
        
        <el-divider />
        
        <div v-if="testResults.length > 0">
          <h3>测试结果:</h3>
          <el-table :data="testResults" style="width: 100%">
            <el-table-column prop="name" label="测试项目" width="200" />
            <el-table-column prop="success" label="状态" width="100">
              <template #default="{ row }">
                <el-tag :type="row.success ? 'success' : 'danger'">
                  {{ row.success ? '成功' : '失败' }}
                </el-tag>
              </template>
            </el-table-column>
            <el-table-column prop="message" label="详情" />
          </el-table>
        </div>
        
        <div v-if="mockData">
          <h3>Mock数据示例:</h3>
          <el-collapse>
            <el-collapse-item title="仪表盘统计" name="dashboard">
              <pre>{{ JSON.stringify(mockData.dashboard, null, 2) }}</pre>
            </el-collapse-item>
            <el-collapse-item title="AGV列表" name="agv">
              <pre>{{ JSON.stringify(mockData.agv, null, 2) }}</pre>
            </el-collapse-item>
          </el-collapse>
        </div>
      </el-space>
    </el-card>
  </div>
</template>

<script setup lang="ts">
import { ref } from 'vue'
import { ElMessage } from 'element-plus'
import { dashboardApi, agvApi } from '@/api'

const testing = ref(false)
const testResults = ref<any[]>([])
const mockData = ref<any>({})

const runTests = async () => {
  testing.value = true
  testResults.value = []
  mockData.value = {}
  
  console.log('🧪 开始Mock API测试...')
  
  const tests = [
    {
      name: '仪表盘统计',
      key: 'dashboard',
      test: () => dashboardApi.getStats()
    },
    {
      name: 'AGV列表',
      key: 'agv',
      test: () => agvApi.getList()
    },
    {
      name: 'AGV详情',
      key: 'agvDetail',
      test: () => agvApi.getDetail('AGV-001')
    },
    {
      name: 'AGV实时状态',
      key: 'agvRealtime',
      // nan_T 2026-09-24: getRealTimeStatus 参数为 number 类型
      test: () => agvApi.getRealTimeStatus(1)
    }
  ]
  
  for (const { name, key, test } of tests) {
    try {
      console.log(`🔍 测试 ${name}...`)
      const response = await test()
      console.log(`✅ ${name} 测试成功:`, response)
      
      testResults.value.push({
        name,
        success: true,
        message: '测试通过'
      })
      
      if (key === 'dashboard' || key === 'agv') {
        mockData.value[key] = response.data
      }
    } catch (error) {
      console.error(`❌ ${name} 测试失败:`, error)
      testResults.value.push({
        name,
        success: false,
        message: error instanceof Error ? error.message : '未知错误'
      })
    }
  }
  
  const successCount = testResults.value.filter(r => r.success).length
  const totalCount = testResults.value.length
  
  if (successCount === totalCount) {
    ElMessage.success(`🎉 所有Mock API测试通过！(${successCount}/${totalCount})`)
  } else {
    ElMessage.warning(`⚠️ 部分Mock API测试失败 (${successCount}/${totalCount})`)
  }
  
  testing.value = false
}
</script>

<style scoped>
.mock-test {
  padding: 20px;
}

pre {
  background: #f5f5f5;
  padding: 10px;
  border-radius: 4px;
  overflow-x: auto;
  font-size: 12px;
  max-height: 300px;
  overflow-y: auto;
}
</style> 