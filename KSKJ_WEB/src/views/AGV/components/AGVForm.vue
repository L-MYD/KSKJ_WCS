<template>
  <div class="agv-form">
    <el-form
      ref="formRef"
      :model="form"
      :rules="rules"
      label-width="100px"
      size="default"
    >
      <!-- 基本信息 -->
      <el-card class="form-card">
        <template #header>
          <span>基本信息</span>
        </template>
        <el-row :gutter="20">
          <el-col :span="12">
            <el-form-item label="设备名称" prop="name">
              <el-input v-model="form.name" placeholder="请输入设备名称" />
            </el-form-item>
          </el-col>
          <el-col :span="12">
            <el-form-item label="设备型号" prop="model">
              <el-select v-model="form.model" placeholder="请选择设备型号" style="width: 100%;">
                <el-option label="AGV-Pro-2000" value="AGV-Pro-2000" />
                <el-option label="AGV-Lite-1500" value="AGV-Lite-1500" />
                <el-option label="AGV-Heavy-3000" value="AGV-Heavy-3000" />
              </el-select>
            </el-form-item>
          </el-col>
        </el-row>
        <el-row :gutter="20">
          <el-col :span="12">
            <el-form-item label="序列号" prop="serialNumber">
              <el-input v-model="form.serialNumber" placeholder="请输入序列号" />
            </el-form-item>
          </el-col>
          <el-col :span="12">
            <el-form-item label="IP地址" prop="ip">
              <el-input v-model="form.ip" placeholder="请输入IP地址" />
            </el-form-item>
          </el-col>
        </el-row>
        <el-row :gutter="20">
          <el-col :span="12">
            <el-form-item label="固件版本">
              <el-input v-model="form.firmware" placeholder="请输入固件版本" />
            </el-form-item>
          </el-col>
          <el-col :span="12">
            <el-form-item label="最大载重" prop="maxLoadWeight">
              <el-input-number 
                v-model="form.maxLoadWeight" 
                :min="0" 
                :max="5000"
                placeholder="最大载重(kg)"
                style="width: 100%;"
              />
            </el-form-item>
          </el-col>
        </el-row>
      </el-card>

      <!-- 性能参数 -->
      <el-card class="form-card">
        <template #header>
          <span>性能参数</span>
        </template>
        <el-row :gutter="20">
          <el-col :span="12">
            <el-form-item label="最大速度" prop="maxSpeed">
              <el-input-number 
                v-model="form.maxSpeed" 
                :min="0" 
                :max="100"
                :precision="1"
                placeholder="最大速度(m/s)"
                style="width: 100%;"
              />
            </el-form-item>
          </el-col>
          <el-col :span="12">
            <el-form-item label="加速度" prop="acceleration">
              <el-input-number 
                v-model="form.acceleration" 
                :min="0" 
                :max="50"
                :precision="1"
                placeholder="加速度(m/s²)"
                style="width: 100%;"
              />
            </el-form-item>
          </el-col>
        </el-row>
        <el-row :gutter="20">
          <el-col :span="12">
            <el-form-item label="电池容量">
              <el-input-number 
                v-model="form.batteryCapacity" 
                :min="0" 
                :max="1000"
                placeholder="电池容量(Ah)"
                style="width: 100%;"
              />
            </el-form-item>
          </el-col>
          <el-col :span="12">
            <el-form-item label="充电功率">
              <el-input-number 
                v-model="form.chargingPower" 
                :min="0" 
                :max="10000"
                placeholder="充电功率(W)"
                style="width: 100%;"
              />
            </el-form-item>
          </el-col>
        </el-row>
      </el-card>

      <!-- 初始位置 -->
      <el-card class="form-card">
        <template #header>
          <span>初始位置</span>
        </template>
        <el-row :gutter="20">
          <el-col :span="8">
            <el-form-item label="X坐标" prop="position.x">
              <el-input-number 
                v-model="form.position.x" 
                :min="0" 
                :max="1000"
                placeholder="X坐标"
                style="width: 100%;"
              />
            </el-form-item>
          </el-col>
          <el-col :span="8">
            <el-form-item label="Y坐标" prop="position.y">
              <el-input-number 
                v-model="form.position.y" 
                :min="0" 
                :max="800"
                placeholder="Y坐标"
                style="width: 100%;"
              />
            </el-form-item>
          </el-col>
          <el-col :span="8">
            <el-form-item label="楼层" prop="position.floor">
              <el-input-number 
                v-model="form.position.floor" 
                :min="1" 
                :max="10"
                placeholder="楼层"
                style="width: 100%;"
              />
            </el-form-item>
          </el-col>
        </el-row>
        <el-row :gutter="20">
          <el-col :span="12">
            <el-form-item label="朝向角度">
              <el-input-number 
                v-model="form.position.angle" 
                :min="0" 
                :max="360"
                placeholder="朝向角度(°)"
                style="width: 100%;"
              />
            </el-form-item>
          </el-col>
        </el-row>
      </el-card>

      <!-- 传感器配置 -->
      <el-card class="form-card">
        <template #header>
          <span>传感器配置</span>
        </template>
        <el-row :gutter="20">
          <el-col :span="6">
            <el-form-item label="激光雷达">
              <el-switch v-model="form.sensors.lidar" />
            </el-form-item>
          </el-col>
          <el-col :span="6">
            <el-form-item label="摄像头">
              <el-switch v-model="form.sensors.camera" />
            </el-form-item>
          </el-col>
          <el-col :span="6">
            <el-form-item label="超声波传感器">
              <el-switch v-model="form.sensors.ultrasonic" />
            </el-form-item>
          </el-col>
          <el-col :span="6">
            <el-form-item label="急停按钮">
              <el-switch v-model="form.sensors.emergency" />
            </el-form-item>
          </el-col>
        </el-row>
      </el-card>

      <!-- 维护配置 -->
      <el-card class="form-card">
        <template #header>
          <span>维护配置</span>
        </template>
        <el-row :gutter="20">
          <el-col :span="12">
            <el-form-item label="维护间隔">
              <el-input-number 
                v-model="form.maintenance.interval" 
                :min="1" 
                :max="365"
                placeholder="维护间隔(天)"
                style="width: 100%;"
              />
            </el-form-item>
          </el-col>
          <el-col :span="12">
            <el-form-item label="维护级别">
              <el-select v-model="form.maintenance.maintenanceLevel" placeholder="请选择维护级别" style="width: 100%;">
                <el-option label="良好" value="good" />
                <el-option label="需要关注" value="warning" />
                <el-option label="需要维护" value="critical" />
              </el-select>
            </el-form-item>
          </el-col>
        </el-row>
        <el-row :gutter="20">
          <el-col :span="12">
            <el-form-item label="上次维护">
              <el-date-picker
                v-model="form.maintenance.lastMaintenance"
                type="date"
                placeholder="选择日期"
                style="width: 100%;"
              />
            </el-form-item>
          </el-col>
          <el-col :span="12">
            <el-form-item label="下次维护">
              <el-date-picker
                v-model="form.maintenance.nextMaintenance"
                type="date"
                placeholder="选择日期"
                style="width: 100%;"
              />
            </el-form-item>
          </el-col>
        </el-row>
      </el-card>

      <!-- 备注信息 -->
      <el-card class="form-card">
        <template #header>
          <span>备注信息</span>
        </template>
        <el-form-item label="备注">
          <el-input
            v-model="form.description"
            type="textarea"
            :rows="3"
            placeholder="请输入备注信息"
          />
        </el-form-item>
      </el-card>
    </el-form>

    <!-- 操作按钮 -->
    <div class="form-actions">
      <el-button @click="handleCancel">取消</el-button>
      <el-button type="primary" @click="handleSave" :loading="saving">
        {{ isEdit ? '更新' : '创建' }}
      </el-button>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, computed, watch } from 'vue'
import { ElMessage } from 'element-plus'
import { agvApi } from '@/api'
import type { AGV ,TesAgv} from '@/types'
import { number } from 'echarts'

interface Props {
  agv?: TesAgv | null
}

const props = defineProps<Props>()
const emit = defineEmits<{
  save: []
  cancel: []
}>()

// 响应式数据
const formRef = ref()
const saving = ref(false)

const isEdit = computed(() => !!props.agv)

// 表单数据
const form = reactive({
  id: number,
  name: '',
  model: '',
  serialNumber: '',
  ip: '',
  firmware: '1.0.0',
  maxSpeed: 50,
  acceleration: 10,
  maxLoadWeight: 1000,
  batteryCapacity: 100,
  chargingPower: 3000,
  position: {
    x: 0,
    y: 0,
    floor: 1,
    angle: 0
  },
  sensors: {
    lidar: true,
    camera: true,
    ultrasonic: true,
    emergency: false
  },
  maintenance: {
    interval: 30,
    maintenanceLevel: 'good' as 'good' | 'warning' | 'critical',
    lastMaintenance: '',
    nextMaintenance: ''
  },
  description: ''
})

// 表单验证规则
const rules = {
  name: [
    { required: true, message: '请输入设备名称', trigger: 'blur' },
    { min: 2, max: 50, message: '设备名称长度在 2 到 50 个字符', trigger: 'blur' }
  ],
  model: [
    { required: true, message: '请选择设备型号', trigger: 'change' }
  ],
  serialNumber: [
    { required: true, message: '请输入序列号', trigger: 'blur' },
    { pattern: /^[A-Z0-9]{8,20}$/, message: '序列号格式不正确', trigger: 'blur' }
  ],
  ip: [
    { required: true, message: '请输入IP地址', trigger: 'blur' },
    { pattern: /^(?:(?:25[0-5]|2[0-4][0-9]|[01]?[0-9][0-9]?)\.){3}(?:25[0-5]|2[0-4][0-9]|[01]?[0-9][0-9]?)$/, message: 'IP地址格式不正确', trigger: 'blur' }
  ],
  maxSpeed: [
    { required: true, message: '请输入最大速度', trigger: 'blur' }
  ],
  acceleration: [
    { required: true, message: '请输入加速度', trigger: 'blur' }
  ],
  maxLoadWeight: [
    { required: true, message: '请输入最大载重', trigger: 'blur' }
  ],
  'position.x': [
    { required: true, message: '请输入X坐标', trigger: 'blur' }
  ],
  'position.y': [
    { required: true, message: '请输入Y坐标', trigger: 'blur' }
  ],
  'position.floor': [
    { required: true, message: '请输入楼层', trigger: 'blur' }
  ]
}

// 监听props变化，初始化表单
// watch(() => props.agv, (newAgv) => {
//   if (newAgv) {
//     // 编辑模式，填充表单数据
//     form.id = newAgv.id
//     form.name = newAgv.AgvCode
//     form.model = newAgv.AGVName
//     form.serialNumber = newAgv.serialNumber
//     form.ip = newAgv.ip
//     form.firmware = newAgv.firmware
//     form.maxSpeed = newAgv.maxSpeed
//     form.acceleration = newAgv.acceleration
//     form.maxLoadWeight = newAgv.maxLoadWeight
//     form.position = { ...newAgv.position }
//     form.sensors = { ...newAgv.sensors }
//     form.maintenance = { ...newAgv.maintenance }
//     form.description = newAgv.description || ''
//   } else {
//     // 新增模式，重置表单
//     resetForm()
//   }
// }, { immediate: true })

// 重置表单
const resetForm = () => {
  form.id = number
  form.name = ''
  form.model = ''
  form.serialNumber = ''
  form.ip = ''
  form.firmware = '1.0.0'
  form.maxSpeed = 50
  form.acceleration = 10
  form.maxLoadWeight = 1000
  form.batteryCapacity = 100
  form.chargingPower = 3000
  form.position = {
    x: 0,
    y: 0,
    floor: 1,
    angle: 0
  }
  form.sensors = {
    lidar: true,
    camera: true,
    ultrasonic: true,
    emergency: false
  }
  form.maintenance = {
    interval: 30,
    maintenanceLevel: 'good',
    lastMaintenance: '',
    nextMaintenance: ''
  }
  form.description = ''
}

// 事件处理
const handleSave = async () => {
  try {
    await formRef.value.validate()
    saving.value = true

    const agvData = {
      ...form,
      // 初始化其他必要字段
      status: 'offline' as const,
      battery: 100,
      speed: 0,
      temperature: 25,
      signal: 100,
      loadWeight: 0,
      totalDistance: 0,
      totalRunTime: 0,
      currentTask: undefined,
      lastUpdate: new Date().toLocaleString(),
      statistics: {
        tasksCompleted: 0,
        tasksToday: 0,
        averageSpeed: 0,
        efficiency: 0
      }
    }

    // if (isEdit.value) {
    //   await agvApi.update(form.id, agvData)
    //   ElMessage.success('AGV更新成功')
    // } else {
    //   await agvApi.create(agvData)
    //   ElMessage.success('AGV创建成功')
    // }

    emit('save')
  } catch (error) {
    if (error !== 'validation failed') {
      console.error('保存AGV失败:', error)
      ElMessage.error('保存失败')
    }
  } finally {
    saving.value = false
  }
}

const handleCancel = () => {
  emit('cancel')
}

// 自动计算下次维护时间
watch(() => [form.maintenance.lastMaintenance, form.maintenance.interval], () => {
  if (form.maintenance.lastMaintenance && form.maintenance.interval) {
    const lastDate = new Date(form.maintenance.lastMaintenance)
    const nextDate = new Date(lastDate.getTime() + form.maintenance.interval * 24 * 60 * 60 * 1000)
    form.maintenance.nextMaintenance = nextDate.toISOString().split('T')[0]
  }
})
</script>

<style scoped>
.agv-form {
  padding: 0;
}

.form-card {
  margin-bottom: 20px;
}

.form-card:last-of-type {
  margin-bottom: 0;
}

.form-actions {
  display: flex;
  justify-content: center;
  gap: 16px;
  margin-top: 24px;
  padding-top: 24px;
  border-top: 1px solid #e8e8e8;
}

:deep(.el-card__header) {
  background: #f8f9fa;
  border-bottom: 1px solid #e8e8e8;
}

:deep(.el-form-item__label) {
  font-weight: 500;
  color: #333;
}

:deep(.el-input-number) {
  width: 100%;
}

:deep(.el-switch) {
  --el-switch-on-color: #67c23a;
}
</style> 