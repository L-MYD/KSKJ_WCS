<template>
  <div class="charging-form">
    <el-form :model="form" :rules="rules" ref="formRef" label-width="120px">
      <el-form-item label="充电桩名称" prop="name">
        <el-input v-model="form.name" placeholder="请输入充电桩名称" />
      </el-form-item>
      <el-form-item label="设备型号" prop="model">
        <el-select v-model="form.model" placeholder="请选择设备型号">
          <el-option label="CS-Pro-5000" value="CS-Pro-5000" />
          <el-option label="CS-Fast-3000" value="CS-Fast-3000" />
          <el-option label="CS-Standard-2000" value="CS-Standard-2000" />
        </el-select>
      </el-form-item>
      <el-form-item label="序列号" prop="serialNumber">
        <el-input v-model="form.serialNumber" placeholder="请输入设备序列号" />
      </el-form-item>
      <el-form-item label="IP地址" prop="ip">
        <el-input v-model="form.ip" placeholder="请输入IP地址" />
      </el-form-item>
      <el-form-item label="最大功率" prop="maxPower">
        <el-input-number v-model="form.maxPower" :min="1000" :max="10000" :step="100" />
        <span style="margin-left: 8px;">W</span>
      </el-form-item>
      <el-form-item label="位置信息">
        <el-row :gutter="10">
          <el-col :span="8">
            <el-input-number v-model="form.position.x" placeholder="X坐标" />
          </el-col>
          <el-col :span="8">
            <el-input-number v-model="form.position.y" placeholder="Y坐标" />
          </el-col>
          <el-col :span="8">
            <el-input-number v-model="form.position.floor" :min="1" :max="10" placeholder="楼层" />
          </el-col>
        </el-row>
      </el-form-item>
    </el-form>
    
    <div class="form-actions">
      <el-button @click="$emit('cancel')">取消</el-button>
      <el-button type="primary" @click="handleSave">保存</el-button>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, onMounted } from 'vue'
import { ElMessage } from 'element-plus'
import { chargingApi } from '@/api'
import type { ChargingStation } from '@/types'

interface Props {
  station?: ChargingStation | null
}

const props = defineProps<Props>()
const emit = defineEmits<{
  save: []
  cancel: []
}>()

const formRef = ref()
const form = reactive({
  name: '',
  model: '',
  serialNumber: '',
  ip: '',
  maxPower: 5000,
  position: {
    x: 0,
    y: 0,
    floor: 1
  }
})

const rules = {
  name: [{ required: true, message: '请输入充电桩名称', trigger: 'blur' }],
  model: [{ required: true, message: '请选择设备型号', trigger: 'change' }],
  serialNumber: [{ required: true, message: '请输入序列号', trigger: 'blur' }],
  ip: [
    { required: true, message: '请输入IP地址', trigger: 'blur' },
    { pattern: /^(\d{1,3}\.){3}\d{1,3}$/, message: 'IP地址格式不正确', trigger: 'blur' }
  ],
  maxPower: [{ required: true, message: '请输入最大功率', trigger: 'blur' }]
}

const handleSave = async () => {
  try {
    await formRef.value.validate()
    
    if (props.station) {
      await chargingApi.update(props.station.id, form)
      ElMessage.success('更新成功')
    } else {
      await chargingApi.create(form)
      ElMessage.success('创建成功')
    }
    
    emit('save')
  } catch (error) {
    console.error('保存失败:', error)
    ElMessage.error('保存失败')
  }
}

onMounted(() => {
  if (props.station) {
    Object.assign(form, {
      name: props.station.name,
      model: props.station.model,
      serialNumber: props.station.serialNumber,
      ip: props.station.ip,
      maxPower: props.station.maxPower,
      position: { ...props.station.position }
    })
  }
})
</script>

<style scoped>
.charging-form {
  padding: 20px 0;
}

.form-actions {
  display: flex;
  justify-content: flex-end;
  gap: 12px;
  margin-top: 20px;
}
</style> 