<template>
  <div class="shelf-management">
    <!-- 页面头部 -->
    <!-- <div class="page-header">
      <div class="header-left">
        <h2>货架管理</h2>
        <p>货架监控、容量管理、利用率统计</p>
      </div>
      <div class="header-right">
        <el-button type="primary" @click="handleQuickAction">
          <el-icon><Plus /></el-icon>
          快速操作
        </el-button>
        <el-button @click="handleSystemSettings">
          <el-icon><Setting /></el-icon>
          系统设置
        </el-button>
      </div>
    </div> -->
    <router-view />
    <!-- 标签页导航 -->
    <!-- <el-tabs 
      v-model="activeTab" 
      type="card" 
      class="shelf-tabs"
      @tab-change="handleTabChange"
    >
      <el-tab-pane label="货架监控" name="monitoring">
        <template #label>
          <span class="tab-label">
            <el-icon><Monitor /></el-icon>
            货架监控
          </span>
        </template>
        <ShelfMonitoring />
      </el-tab-pane>

      <el-tab-pane label="容量管理" name="capacity">
        <template #label>
          <span class="tab-label">
            <el-icon><Box /></el-icon>
            容量管理
          </span>
        </template>
        <CapacityManagement />
      </el-tab-pane>

      <el-tab-pane label="利用率统计" name="utilization">
        <template #label>
          <span class="tab-label">
            <el-icon><TrendCharts /></el-icon>
            利用率统计
          </span>
        </template>
        <UtilizationStats />
      </el-tab-pane>
    </el-tabs> -->
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { ElMessage } from 'element-plus'
import CapacityManagement from './components/CapacityManagement.vue'
import UtilizationStats from './components/UtilizationStats.vue'

const route = useRoute()
const router = useRouter()

// 当前激活的标签页
const activeTab = ref('monitoring')

// 监听路由变化，同步标签页状态
watch(
  () => route.path,
  (newPath) => {
    if (newPath.includes('/shelf/monitoring')) {
      activeTab.value = 'monitoring'
    } else if (newPath.includes('/shelf/capacity')) {
      activeTab.value = 'capacity'
    } else if (newPath.includes('/shelf/utilization')) {
      activeTab.value = 'utilization'
    }
  },
  { immediate: true }
)

// 标签页切换处理
const handleTabChange = (tabName: string) => {
  const routeMap: Record<string, string> = {
    monitoring: '/shelf/monitoring',
    capacity: '/shelf/capacity',
    utilization: '/shelf/utilization'
  }
  
  const targetRoute = routeMap[tabName]
  if (targetRoute && route.path !== targetRoute) {
    router.push(targetRoute)
  }
}

// 快速操作
const handleQuickAction = () => {
  ElMessage.info('快速操作功能开发中')
}

// 系统设置
const handleSystemSettings = () => {
  ElMessage.info('系统设置功能开发中')
}

onMounted(() => {
  // 根据当前路由设置默认标签页
  if (route.path === '/shelf' || route.path === '/shelf/') {
    router.replace('/shelf/monitoring')
  }
})
</script>

<style scoped>
.shelf-management {
  padding: 0;
  height: 100%;
  display: flex;
  flex-direction: column;
}

.page-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 20px 24px;
  background: #fff;
  border-bottom: 1px solid #e8e8e8;
  margin-bottom: 0;
}

.header-left h2 {
  margin: 0 0 4px 0;
  font-size: 24px;
  font-weight: 600;
  color: #333;
}

.header-left p {
  margin: 0;
  font-size: 14px;
  color: #666;
}

.header-right {
  display: flex;
  gap: 12px;
}

.shelf-tabs {
  flex: 1;
  display: flex;
  flex-direction: column;
  background: #fff;
}

.shelf-tabs :deep(.el-tabs__header) {
  margin: 0;
  padding: 0 24px;
  background: #f8f9fa;
  border-bottom: 1px solid #e8e8e8;
}

.shelf-tabs :deep(.el-tabs__nav-wrap) {
  padding: 12px 0;
}

.shelf-tabs :deep(.el-tabs__item) {
  height: 40px;
  line-height: 40px;
  padding: 0 20px;
  margin-right: 8px;
  border: 1px solid #d9d9d9;
  border-radius: 6px 6px 0 0;
  background: #fff;
  color: #666;
  font-weight: 500;
  transition: all 0.3s ease;
}

.shelf-tabs :deep(.el-tabs__item:hover) {
  color: #409eff;
  border-color: #409eff;
}

.shelf-tabs :deep(.el-tabs__item.is-active) {
  background: #409eff;
  border-color: #409eff;
  color: #fff;
}

.shelf-tabs :deep(.el-tabs__content) {
  flex: 1;
  padding: 24px;
  overflow: auto;
}

.shelf-tabs :deep(.el-tab-pane) {
  height: 100%;
}

.tab-label {
  display: flex;
  align-items: center;
  gap: 6px;
}

.tab-label .el-icon {
  font-size: 16px;
}

/* 响应式设计 */
@media (max-width: 768px) {
  .page-header {
    flex-direction: column;
    align-items: flex-start;
    gap: 16px;
    padding: 16px;
  }
  
  .header-right {
    width: 100%;
    justify-content: flex-end;
  }
  
  .shelf-tabs :deep(.el-tabs__header) {
    padding: 0 16px;
  }
  
  .shelf-tabs :deep(.el-tabs__content) {
    padding: 16px;
  }
  
  .shelf-tabs :deep(.el-tabs__item) {
    padding: 0 12px;
    font-size: 14px;
  }
  
  .tab-label {
    gap: 4px;
  }
  
  .tab-label .el-icon {
    font-size: 14px;
  }
}

/* 深色主题适配 */
@media (prefers-color-scheme: dark) {
  .page-header {
    background: #1f1f1f;
    border-bottom-color: #333;
  }
  
  .header-left h2 {
    color: #fff;
  }
  
  .header-left p {
    color: #ccc;
  }
  
  .shelf-tabs {
    background: #1f1f1f;
  }
  
  .shelf-tabs :deep(.el-tabs__header) {
    background: #2a2a2a;
    border-bottom-color: #333;
  }
  
  .shelf-tabs :deep(.el-tabs__item) {
    background: #1f1f1f;
    border-color: #444;
    color: #ccc;
  }
  
  .shelf-tabs :deep(.el-tabs__item:hover) {
    color: #409eff;
    border-color: #409eff;
  }
  
  .shelf-tabs :deep(.el-tabs__item.is-active) {
    background: #409eff;
    border-color: #409eff;
    color: #fff;
  }
}

/* 打印样式 */
@media print {
  .page-header {
    border-bottom: 2px solid #000;
  }
  
  .header-right {
    display: none;
  }
  
  .shelf-tabs :deep(.el-tabs__header) {
    display: none;
  }
  
  .shelf-tabs :deep(.el-tabs__content) {
    padding: 0;
  }
}

/* 高对比度模式 */
@media (prefers-contrast: high) {
  .page-header {
    border-bottom: 2px solid #000;
  }
  
  .shelf-tabs :deep(.el-tabs__item) {
    border: 2px solid #000;
  }
  
  .shelf-tabs :deep(.el-tabs__item.is-active) {
    background: #000;
    color: #fff;
  }
}

/* 动画效果 */
.shelf-tabs :deep(.el-tabs__item) {
  position: relative;
  overflow: hidden;
}

.shelf-tabs :deep(.el-tabs__item::before) {
  content: '';
  position: absolute;
  top: 0;
  left: -100%;
  width: 100%;
  height: 100%;
  background: linear-gradient(90deg, transparent, rgba(255, 255, 255, 0.2), transparent);
  transition: left 0.5s ease;
}

.shelf-tabs :deep(.el-tabs__item:hover::before) {
  left: 100%;
}

/* 无障碍支持 */
.shelf-tabs :deep(.el-tabs__item:focus) {
  outline: 2px solid #409eff;
  outline-offset: 2px;
}

/* 加载状态 */
.shelf-tabs :deep(.el-tab-pane) {
  position: relative;
}

.shelf-tabs :deep(.el-tab-pane.loading) {
  pointer-events: none;
}

.shelf-tabs :deep(.el-tab-pane.loading::before) {
  content: '';
  position: absolute;
  top: 0;
  left: 0;
  right: 0;
  bottom: 0;
  background: rgba(255, 255, 255, 0.8);
  z-index: 1000;
}

.shelf-tabs :deep(.el-tab-pane.loading::after) {
  content: '';
  position: absolute;
  top: 50%;
  left: 50%;
  width: 32px;
  height: 32px;
  margin: -16px 0 0 -16px;
  border: 3px solid #f3f3f3;
  border-top: 3px solid #409eff;
  border-radius: 50%;
  animation: spin 1s linear infinite;
  z-index: 1001;
}

@keyframes spin {
  0% { transform: rotate(0deg); }
  100% { transform: rotate(360deg); }
}
</style> 