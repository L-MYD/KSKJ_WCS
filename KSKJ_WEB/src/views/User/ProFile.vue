<template>
  <div class="profile-container">
    <el-card class="profile-card">
      <template #header>
        <div class="card-header">
          <span>个人设置</span>
        </div>
      </template>

      <el-form ref="formRef" :model="form" :rules="rules" label-width="100px">
        <el-tabs v-model="activeTab">
          <!-- 基本信息 -->
          <el-tab-pane label="基本信息" name="basic">
            <el-form-item label="用户名" prop="userName">
              <el-input v-model="form.userName" disabled />
            </el-form-item>
            
            <el-form-item label="姓名" prop="realName">
              <el-input v-model="form.realName" placeholder="请输入真实姓名" />
            </el-form-item>
            
            <el-form-item label="角色" prop="role">
              <el-tag :type="getRoleType(form.role)" size="large">
                {{ getRoleText(form.role) }}
              </el-tag>
              <span class="role-tip">（角色由管理员分配，无法自行修改）</span>
            </el-form-item>
          </el-tab-pane>

          <!-- 修改密码 -->
          <el-tab-pane label="修改密码" name="password">
            <el-form-item label="当前密码" prop="currentPassword">
              <el-input 
                v-model="form.currentPassword" 
                type="password" 
                placeholder="请输入当前密码"
                show-password
              />
            </el-form-item>
            
            <el-form-item label="新密码" prop="newPassword">
              <el-input 
                v-model="form.newPassword" 
                type="password" 
                placeholder="请输入新密码"
                show-password
              />
              <div class="password-tips">
                <span :class="{'text-success': passwordStrength >= 1}">弱</span>
                <span :class="{'text-success': passwordStrength >= 2}">中</span>
                <span :class="{'text-success': passwordStrength >= 3}">强</span>
              </div>
            </el-form-item>
            
            <el-form-item label="确认密码" prop="confirmPassword">
              <el-input 
                v-model="form.confirmPassword" 
                type="password" 
                placeholder="请再次输入新密码"
                show-password
              />
            </el-form-item>
          </el-tab-pane>
        </el-tabs>

        <div class="form-actions">
          <el-button type="primary" @click="handleSave">保存设置</el-button>
          <el-button @click="handleReset">重置</el-button>
        </div>
      </el-form>
    </el-card>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, computed, onMounted } from 'vue'
import { ElMessage } from 'element-plus'
import type { FormInstance, FormRules } from 'element-plus'
import Cookies from 'js-cookie'
import { authApi } from '@/api'

// nan_T 2026-12-14：当前登录用户 Id（修改密码需要）
const currentUserId = ref<number | undefined>(undefined)

interface UserProfile {
  userName: string
  realName: string
  email: string
  phone: string
  role: number
  currentPassword: string
  newPassword: string
  confirmPassword: string
  theme: string
  language: string
  layout: string
  autoRefresh: boolean
  refreshInterval: number
}

const formRef = ref<FormInstance>()
const activeTab = ref('basic')

const form = reactive<UserProfile>({
  userName: '',
  realName: '',
  email: '',
  phone: '',
  role: 0,
  currentPassword: '',
  newPassword: '',
  confirmPassword: '',
  theme: 'default',
  language: 'zh-CN',
  layout: 'default',
  autoRefresh: true,
  refreshInterval: 60
})

// 密码强度计算
const passwordStrength = computed(() => {
  const password = form.newPassword
  if (!password) return 0
  
  let strength = 0
  if (password.length >= 8) strength++
  if (/[a-z]/.test(password) && /[A-Z]/.test(password)) strength++
  if (/[0-9]/.test(password)) strength++
  if (/[^a-zA-Z0-9]/.test(password)) strength++
  
  return Math.min(strength, 3)
})

// 验证规则
const validatePassword = (rule: any, value: string, callback: Function) => {
  if (activeTab.value === 'password' && value) {
    if (value.length < 6) {
      callback(new Error('密码长度不能小于6位'))
    } 
    // else if (!/(?=.*[a-z])(?=.*[A-Z])(?=.*\d)/.test(value)) {
    //   callback(new Error('密码必须包含大小写字母和数字'))
    // }
  }
  callback()
}

const validateConfirm = (rule: any, value: string, callback: Function) => {
  if (activeTab.value === 'password' && value !== form.newPassword) {
    callback(new Error('两次输入的密码不一致'))
  }
  callback()
}

const rules: FormRules = {
  realName: [
    { required: true, message: '请输入姓名', trigger: 'blur' }
  ],
  currentPassword: [
    { required: true, message: '请输入当前密码', trigger: 'blur' }
  ],
  newPassword: [
    { required: true, message: '请输入新密码', trigger: 'blur' },
    { validator: validatePassword, trigger: 'blur' }
  ],
  confirmPassword: [
    { required: true, message: '请确认新密码', trigger: 'blur' },
    { validator: validateConfirm, trigger: 'blur' }
  ]
}

// 获取用户数据
const loadUserData = () => {
  try {
    const userCookie = Cookies.get('user')
    if (userCookie) {
      const userData = JSON.parse(userCookie)
      currentUserId.value = userData.id
      form.userName = userData.userName || ''
      form.realName = userData.realName || userData.userName || ''
      form.email = userData.email || ''
      form.phone = userData.phone || ''
      form.role = userData.role || 0
      
      // 加载保存的设置
      const settings = localStorage.getItem(`user_settings_${form.userName}`)
      if (settings) {
        const savedSettings = JSON.parse(settings)
        Object.assign(form, savedSettings)
      }
    }
  } catch (error) {
    console.error('加载用户数据失败:', error)
  }
}

const getRoleText = (role: number) => {
  const map: Record<number, string> = {
    0: '管理员',
    1: '操作员',
    2: '观察员',
  }
  return map[role] || `角色${role}`
}

const getRoleType = (role: number) => {
  const map: Record<number, string> = {
    0: 'danger',
    1: 'warning',
    2: 'info',
  }
  return map[role] || 'info'
}

const handleSave = async () => {
  try {
    await formRef.value?.validate()
    
    // 保存用户设置到本地存储
    const settings = {
      theme: form.theme,
      language: form.language,
      layout: form.layout,
      autoRefresh: form.autoRefresh,
      refreshInterval: form.refreshInterval,
      email: form.email,
      phone: form.phone,
      realName: form.realName
    }
    
    localStorage.setItem(`user_settings_${form.userName}`, JSON.stringify(settings))
    
    // 如果是修改密码，需要单独处理
    if (activeTab.value === 'password') {
      // nan_T 2026-12-14：调用宁波后端用户更新接口修改密码
      if (!currentUserId.value) {
        ElMessage.error('无法识别当前用户，请重新登录')
        return
      }
      await authApi.update({
        Id: currentUserId.value,
        UserName: form.userName,
        Password: form.newPassword
      })
      ElMessage.success('密码修改成功，请重新登录')
      // 清空密码字段
      form.currentPassword = ''
      form.newPassword = ''
      form.confirmPassword = ''
    } else {
      ElMessage.success('设置保存成功')
    }
  } catch (error) {
    console.error('保存失败:', error)
  }
}

const handleReset = () => {
  if (activeTab.value === 'password') {
    form.currentPassword = ''
    form.newPassword = ''
    form.confirmPassword = ''
  } else {
    loadUserData()
  }
}

onMounted(() => {
  loadUserData()
})
</script>

<style scoped>
.profile-container {
  padding: 20px;
}

.profile-card {
  max-width: 800px;
  margin: 0 auto;
}

.card-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
}

.form-actions {
  margin-top: 20px;
  text-align: center;
}

.role-tip {
  margin-left: 10px;
  color: #999;
  font-size: 12px;
}

.password-tips {
  display: flex;
  gap: 10px;
  margin-top: 5px;
}

.password-tips span {
  flex: 1;
  text-align: center;
  padding: 2px 0;
  border-radius: 2px;
  background: #f5f5f5;
  color: #999;
}

.password-tips span.text-success {
  background: #67c23a;
  color: white;
}

.switch-tip {
  margin-left: 10px;
  color: #999;
  font-size: 12px;
}

:deep(.el-tabs__content) {
  padding: 20px 0;
}

:deep(.el-form-item) {
  margin-bottom: 22px;
}
</style>