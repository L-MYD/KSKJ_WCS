<template>
  <!-- NAN_T 2026-10-14: 紧急任务页面（紧急出库/紧急入库/紧急补空托盘垛，均不上报WMS） -->
  <div class="emergency-task">
    <el-row :gutter="16">
      <!-- 紧急出库 -->
      <el-col :xs="24" :md="8">
        <el-card shadow="hover">
          <template #header>
            <div class="card-header">
              <span class="card-title">紧急出库</span>
              <el-tag type="warning" size="small">不上报WMS</el-tag>
            </div>
          </template>
          <el-form ref="outboundFormRef" :model="outboundForm" :rules="commonRules" label-width="90px">
            <el-form-item label="容器号" prop="containerNo">
              <el-input v-model="outboundForm.containerNo" placeholder="请输入容器号" clearable />
            </el-form-item>
            <el-form-item label="WMS货位号" prop="wmsLocation">
              <el-input v-model="outboundForm.wmsLocation" placeholder="请输入源货位的WMS货位号" clearable />
            </el-form-item>
            <el-form-item label="出库站点" prop="station">
              <el-select v-model="outboundForm.station" placeholder="请选择出库站点" filterable style="width: 100%">
                <el-option
                  v-for="s in outboundStations"
                  :key="s.plcStationName"
                  :label="stationLabel(s)"
                  :value="s.plcStationName!"
                />
              </el-select>
            </el-form-item>
            <el-form-item>
              <el-button type="danger" :loading="outboundLoading" @click="submitOutbound">下发紧急出库</el-button>
            </el-form-item>
          </el-form>
        </el-card>
      </el-col>

      <!-- 紧急入库 -->
      <el-col :xs="24" :md="8">
        <el-card shadow="hover">
          <template #header>
            <div class="card-header">
              <span class="card-title">紧急入库</span>
              <el-tag type="warning" size="small">不上报WMS</el-tag>
            </div>
          </template>
          <el-form ref="inboundFormRef" :model="inboundForm" :rules="commonRules" label-width="90px">
            <el-form-item label="容器号" prop="containerNo">
              <el-input v-model="inboundForm.containerNo" placeholder="请输入容器号" clearable />
            </el-form-item>
            <el-form-item label="WMS货位号" prop="wmsLocation">
              <el-input v-model="inboundForm.wmsLocation" placeholder="请输入目标货位的WMS货位号" clearable />
            </el-form-item>
            <el-form-item label="入库站点" prop="station">
              <el-select v-model="inboundForm.station" placeholder="请选择入库站点" filterable style="width: 100%">
                <el-option
                  v-for="s in inboundStations"
                  :key="s.plcStationName"
                  :label="inboundStationLabel(s)"
                  :value="s.plcStationName!"
                />
              </el-select>
            </el-form-item>
            <el-form-item>
              <el-button type="primary" :loading="inboundLoading" @click="submitInbound">下发紧急入库</el-button>
            </el-form-item>
          </el-form>
        </el-card>
      </el-col>

      <!-- 紧急补空托盘垛 -->
      <el-col :xs="24" :md="8">
        <el-card shadow="hover">
          <template #header>
            <div class="card-header">
              <span class="card-title">紧急补空托盘垛</span>
              <el-tag type="warning" size="small">不上报WMS</el-tag>
            </div>
          </template>
          <el-form ref="palletFormRef" :model="palletForm" :rules="palletRules" label-width="90px">
            <el-form-item label="容器号" prop="containerNo">
              <el-input v-model="palletForm.containerNo" placeholder="请输入空托盘垛容器号" clearable />
            </el-form-item>
            <el-form-item label="搬运路径">
              <!-- NAN_T 2026-10-21: 补空托盘起点取 PORT02 的接驳工位（工位号-1），不由站点本身出发 -->
              <el-tag>{{ palletFromLabel }}</el-tag>
              <el-icon style="margin: 0 6px"><Right /></el-icon>
              <el-tag type="success">拆码盘机 P_BUFFER</el-tag>
            </el-form-item>
            <el-form-item>
              <el-button type="success" :loading="palletLoading" @click="submitPallet">下发补空托盘</el-button>
            </el-form-item>
          </el-form>
        </el-card>
      </el-col>
    </el-row>

    <el-alert
      title="紧急任务说明"
      type="info"
      :closable="false"
      style="margin-top: 16px"
      description="紧急出库：TES四向车从储位搬运至库区出库口，再由输送线搬运至指定出库站点；紧急入库：输送线从入库接驳工位（所选入库站点工位号-1）搬运至库区入库口，再由TES四向车搬运至目标储位；紧急补空托盘垛：输送线从 PORT02 接驳工位（工位号-1）搬运至拆码盘机。三类任务均只在WCS本地创建并调度，不上报WMS。"
    />
  </div>
</template>

<script setup lang="ts">
// NAN_T 2026-10-14: 紧急任务组件——调用 WCS 紧急任务接口，任务仅在本地创建调度，不上报WMS
import { ref, computed, onMounted } from 'vue'
import { ElMessage, FormInstance, FormRules } from 'element-plus'
import { Right } from '@element-plus/icons-vue'
import { emergencyApi, stationNameApi, StationNameMap } from '@/api'

// 站点列表（出库/入库下拉数据源）
// NAN_T 2026-10-14: 后端 station-names 接口实际返回 camelCase 字段（stationType/plcStationName），
// 使用 PascalCase 访问会得到 undefined 导致下拉"无数据"
const stations = ref<StationNameMap[]>([])
const outboundStations = ref<StationNameMap[]>([])
const inboundStations = ref<StationNameMap[]>([])

// 表单
const outboundFormRef = ref<FormInstance>()
const inboundFormRef = ref<FormInstance>()
const palletFormRef = ref<FormInstance>()
const outboundForm = ref({ containerNo: '', wmsLocation: '', station: '' })
const inboundForm = ref({ containerNo: '', wmsLocation: '', station: '' })
const palletForm = ref({ containerNo: '' })

const outboundLoading = ref(false)
const inboundLoading = ref(false)
const palletLoading = ref(false)

const commonRules: FormRules = {
  containerNo: [{ required: true, message: '请输入容器号', trigger: 'blur' }],
  wmsLocation: [{ required: true, message: '请输入WMS货位号', trigger: 'blur' }],
  station: [{ required: true, message: '请选择站点', trigger: 'change' }]
}
const palletRules: FormRules = {
  containerNo: [{ required: true, message: '请输入容器号', trigger: 'blur' }]
}

// 站点下拉文案：WMS站点名（楼层描述）；value仍用plcStationName供后端下发TES/PLC
const stationLabel = (s: StationNameMap) => {
  // NAN_T 2026-10-14: 展示使用WMS命名规则，优先wmsStationName；无WMS命名的站点fallback到plcStationName
  const name = s.wmsStationName || s.plcStationName || ''
  const desc = s.storageArea || ''
  return desc ? `${name}（${desc}）` : name
}

// NAN_T 2026-10-20: 紧急入库起点为接驳工位（入库口=所选入库站点PLC工位号-1），标签同步展示实际起点
const inboundStationLabel = (s: StationNameMap) => {
  const base = stationLabel(s)
  const plc = s.plcStationName || ''
  const num = Number(plc)
  return plc && Number.isFinite(num) ? `${base}｜起点 ${num - 1}` : base
}

// NAN_T 2026-10-21: 补空托盘起点为 PORT02 的接驳工位（端口工位号-1），按站点表实时换算，避免写死工位号
const palletFromLabel = computed(() => {
  const port02 = stations.value.find(s => s.wmsStationName === 'PORT02')
  const num = Number(port02?.plcStationName || '')
  return Number.isFinite(num) && num > 0 ? `PORT02 接驳工位 ${num - 1}` : 'PORT02 接驳工位'
})

// 加载站点列表：出库下拉=OUT站点，入库下拉=IN站点
// NAN_T 2026-10-14: 仅展示StorageArea含楼层描述(一楼/二楼/三楼/四楼)的站点，
// 过滤掉库区代码(U/W/X/Y/2F)等无业务含义的站点，避免用户误选内部库区出入口；
// 出/入库站点默认选中一楼站点（一楼整托出库口/一楼入库口）
const loadStations = async () => {
  try {
    const res = await stationNameApi.getList()
    if (res.code === 200 && res.data) {
      stations.value = res.data
      const floorPattern = /一楼|二楼|三楼|四楼/
      outboundStations.value = res.data.filter(s => s.stationType === 'OUT' && floorPattern.test(s.storageArea || ''))
      inboundStations.value = res.data.filter(s => s.stationType === 'IN' && floorPattern.test(s.storageArea || ''))

      // NAN_T 2026-10-14: 出/入库站点默认值填一楼站点
      const defaultOut = outboundStations.value.find(s => (s.storageArea || '').includes('一楼'))
      const defaultIn = inboundStations.value.find(s => (s.storageArea || '').includes('一楼'))
      if (defaultOut?.plcStationName) outboundForm.value.station = defaultOut.plcStationName
      if (defaultIn?.plcStationName) inboundForm.value.station = defaultIn.plcStationName
    }
  } catch (e) {
    console.error('加载站点列表失败', e)
  }
}

// 紧急出库
const submitOutbound = () => {
  outboundFormRef.value?.validate(async (valid) => {
    if (!valid) return
    outboundLoading.value = true
    try {
      const res = await emergencyApi.outbound({
        containerNo: outboundForm.value.containerNo.trim(),
        wmsLocation: outboundForm.value.wmsLocation.trim(),
        station: outboundForm.value.station
      })
      if (res.code === 200) {
        ElMessage.success('紧急出库任务下发成功（不上报WMS）')
        outboundFormRef.value?.resetFields()
        // NAN_T 2026-10-14: resetFields 会清空站点默认值，重新回填一楼站点
        const defaultOut = outboundStations.value.find(s => (s.storageArea || '').includes('一楼'))
        if (defaultOut?.plcStationName) outboundForm.value.station = defaultOut.plcStationName
      } else {
        ElMessage.error(res.message || '紧急出库下发失败')
      }
    } catch (e: any) {
      ElMessage.error(e?.message || '紧急出库下发失败')
    } finally {
      outboundLoading.value = false
    }
  })
}

// 紧急入库
const submitInbound = () => {
  inboundFormRef.value?.validate(async (valid) => {
    if (!valid) return
    inboundLoading.value = true
    try {
      const res = await emergencyApi.inbound({
        containerNo: inboundForm.value.containerNo.trim(),
        wmsLocation: inboundForm.value.wmsLocation.trim(),
        station: inboundForm.value.station
      })
      if (res.code === 200) {
        ElMessage.success('紧急入库任务下发成功（不上报WMS）')
        inboundFormRef.value?.resetFields()
        // NAN_T 2026-10-14: resetFields 会清空站点默认值，重新回填一楼站点
        const defaultIn = inboundStations.value.find(s => (s.storageArea || '').includes('一楼'))
        if (defaultIn?.plcStationName) inboundForm.value.station = defaultIn.plcStationName
      } else {
        ElMessage.error(res.message || '紧急入库下发失败')
      }
    } catch (e: any) {
      ElMessage.error(e?.message || '紧急入库下发失败')
    } finally {
      inboundLoading.value = false
    }
  })
}

// 紧急补空托盘垛
const submitPallet = () => {
  palletFormRef.value?.validate(async (valid) => {
    if (!valid) return
    palletLoading.value = true
    try {
      const res = await emergencyApi.emptyPallet(palletForm.value.containerNo.trim())
      if (res.code === 200) {
        ElMessage.success(`补空托盘任务下发成功（${palletFromLabel.value} → P_BUFFER，不上报WMS）`)
        palletFormRef.value?.resetFields()
      } else {
        ElMessage.error(res.message || '补空托盘下发失败')
      }
    } catch (e: any) {
      ElMessage.error(e?.message || '补空托盘下发失败')
    } finally {
      palletLoading.value = false
    }
  })
}

onMounted(() => {
  loadStations()
})
</script>

<style scoped>
.emergency-task {
  padding: 0;
}

.card-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
}

.card-title {
  font-size: 16px;
  font-weight: 600;
  color: #303133;
}
</style>
