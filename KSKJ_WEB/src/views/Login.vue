<template>
  <div class="login-container">
    <div class="login-background">
      <div class="bg-animation"></div>
    </div>
    
    <div class="login-card">
      <div class="login-header">
        <div class="logo">
          <el-icon size="48" color="#667eea">
            <Setting />
          </el-icon>
        </div>
        <h1>宁波WCS仓储控制系统</h1>
        <p>Ningbo Warehouse Control System</p>
      </div>
      
      <el-form
        ref="loginFormRef"
        :model="loginForm"
        :rules="loginRules"
        class="login-form"
        size="large"
        @keyup.enter="handleLogin"
      >
        <el-form-item prop="username">
          <el-input
            v-model="loginForm.username"
            placeholder="请输入用户名"
            prefix-icon="User"
            clearable
          />
        </el-form-item>
        
        <el-form-item prop="password">
          <el-input
            v-model="loginForm.password"
            type="password"
            placeholder="请输入密码"
            prefix-icon="Lock"
            show-password
            clearable
          />
        </el-form-item>
        
        <el-form-item>
          <div class="login-options">
            <el-checkbox v-model="loginForm.remember">记住密码</el-checkbox>
          </div>
        </el-form-item>
        
        <el-form-item>
          <el-button
            type="primary"
            class="login-button"
            :loading="loading"
            @click="handleLogin"
          >
            {{ loading ? '登录中...' : '登录' }}
          </el-button>
        </el-form-item>

        <!-- 注册链接 -->
        <div class="register-link">
          <span>还没有账户？</span>
          <el-link type="primary" :underline="false" @click="showRegisterDialog">立即注册</el-link>
        </div>
      </el-form>
    </div>

    <!-- 注册弹窗 -->
    <el-dialog
      v-model="registerDialogVisible"
      title="用户注册"
      width="500px"
      :close-on-click-modal="false"
      :close-on-press-escape="false"
    >
      <el-form
        ref="registerFormRef"
        :model="registerForm"
        :rules="registerRules"
        label-width="80px"
        size="large"
        @keyup.enter="handleRegister"
      >
        <el-form-item label="用户名" prop="username">
          <el-input
            v-model="registerForm.username"
            placeholder="请输入用户名 (3-20个字符)"
            clearable
          />
        </el-form-item>
        
        <el-form-item label="密码" prop="password">
          <el-input
            v-model="registerForm.password"
            type="password"
            placeholder="请输入密码 (6-20个字符)"
            show-password
            clearable
          />
        </el-form-item>
        
        <el-form-item label="确认密码" prop="confirmPassword">
          <el-input
            v-model="registerForm.confirmPassword"
            type="password"
            placeholder="请再次输入密码"
            show-password
            clearable
          />
        </el-form-item>               
        
        <el-form-item label="角色" prop="userrole">
          <el-select
            v-model="registerForm.userrole"
            placeholder="请选择角色"
            style="width: 100%"
          >
            <el-option label="操作员" value="1" />
            <el-option label="观察员" value="2" />
            <!-- 管理员账户通常由系统管理员分配，不开放注册 -->
          </el-select>
        </el-form-item>
      </el-form>
      
      <template #footer>
        <div class="dialog-footer">
          <el-button @click="registerDialogVisible = false">取消</el-button>
          <el-button
            type="primary"
            :loading="registerLoading"
            @click="handleRegister"
          >
            {{ registerLoading ? '注册中...' : '注册' }}
          </el-button>
        </div>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive } from 'vue'
import { useRouter } from 'vue-router'
import { ElMessage, type FormInstance, type FormRules } from 'element-plus'
import { Setting } from '@element-plus/icons-vue'
import { useAuthStore } from '@/stores/auth'
import type { LoginRequest, RegisterRequest } from '@/types'
import { authApi } from '@/api'
import Cookies from 'js-cookie'

const router = useRouter()
const authStore = useAuthStore()

// 表单引用
const loginFormRef = ref<FormInstance>()
const registerFormRef = ref<FormInstance>()
const forgotPasswordFormRef = ref<FormInstance>()

// 加载状态
const loading = ref(false)
const registerLoading = ref(false)
const resetLoading = ref(false)

// 弹窗显示状态
const registerDialogVisible = ref(false)
const forgotPasswordVisible = ref(false)

// 登录表单
const loginForm = reactive<LoginRequest>({
  username: '',
  password: '',
  remember: false
})

// 注册表单
const registerForm = reactive<RegisterRequest>({
  username: '',
  password: '',
  confirmPassword: '',
  userrole: '1'  // 默认注册为操作员（宁波后端角色：0-管理员/1-操作员/2-观察员）
})

// 忘记密码表单
const forgotPasswordForm = reactive({
  username: '',
  email: ''
})

// 登录表单验证规则
const loginRules: FormRules = {
  username: [
    { required: true, message: '请输入用户名', trigger: 'blur' },
    { min: 3, max: 20, message: '用户名长度在 3 到 20 个字符', trigger: 'blur' }
  ],
  password: [
    { required: true, message: '请输入密码', trigger: 'blur' },
    { min: 6, max: 20, message: '密码长度在 6 到 20 个字符', trigger: 'blur' }
  ]
}

// 注册表单验证规则
const registerRules: FormRules = {
  username: [
    { required: true, message: '请输入用户名', trigger: 'blur' },
    { min: 3, max: 20, message: '用户名长度在 3 到 20 个字符', trigger: 'blur' }
  ],
  password: [
    { required: true, message: '请输入密码', trigger: 'blur' },
    { min: 6, max: 20, message: '密码长度在 6 到 20 个字符', trigger: 'blur' },
    { 
      validator: (rule, value, callback) => {
        if (value && !/(?=.*[a-zA-Z])(?=.*\d)/.test(value)) {
          callback(new Error('密码必须包含字母和数字'))
        } else {
          callback()
        }
      },
      trigger: 'blur'
    }
  ],
  confirmPassword: [
    { required: true, message: '请再次输入密码', trigger: 'blur' },
    { 
      validator: (rule, value, callback) => {
        if (value !== registerForm.password) {
          callback(new Error('两次输入的密码不一致'))
        } else {
          callback()
        }
      },
      trigger: 'blur'
    }
  ],
  userrole: [
    { required: true, message: '请选择角色', trigger: 'change' }
  ]
}

// 显示注册弹窗
const showRegisterDialog = () => {
  registerDialogVisible.value = true
  // 重置表单
  if (registerFormRef.value) {
    registerFormRef.value.resetFields()
  }
}

// 登录处理
const handleLogin = async () => {
  if (!loginFormRef.value) return
  
  try {
    await loginFormRef.value.validate()
    loading.value = true
    
    console.log('发送登录请求数据:', JSON.stringify(loginForm))
    
    const response = await authApi.login(loginForm)
    
    console.log('登录API响应:', response)
    
    if (response.code === 200 && response.data) {
    const { token: authToken, user: userData, expiresIn } = response.data

    console.log('登录成功，获取到的token:', authToken)
    console.log('用户信息:', userData)

    const expires = new Date(Date.now() + expiresIn * 1000)
    Cookies.set('token', authToken, { expires })
    Cookies.set('user', JSON.stringify(userData), { expires })

    // 同时将用户信息存入localStorage，以便指令发送页面读取
    localStorage.setItem('user', JSON.stringify(userData))

    if (loginForm.remember) {
      localStorage.setItem('rememberedUsername', loginForm.username)
    } else {
      localStorage.removeItem('rememberedUsername')
    }

    ElMessage.success('登录成功')
    router.push('/')
  } else {
      console.error('登录失败，响应码:', response.code, '消息:', response.message)
      ElMessage.error(response.message || '登录失败')
    }
  } catch (error: any) {
    console.error('登录捕获错误:', error)
    
    if (error.response) {
      console.log('HTTP状态码:', error.response.status)
      console.log('响应数据:', error.response.data)
      
      if (error.response.status === 0) {
        ElMessage.error('网络连接失败，请检查后端服务是否启动')
      } else if (error.response.status === 405) {
        ElMessage.error('请求方法不允许，请检查后端路由配置')
      } else if (error.response.status === 500) {
        ElMessage.error('服务器内部错误，请查看后端日志')
      } else {
        ElMessage.error(`服务器错误: ${error.response.status} - ${error.response.data?.message || '请求失败'}`)
      }
    } else if (error.request) {
      console.log('请求对象:', error.request)
      ElMessage.error('网络错误，无法连接到服务器')
    } else {
      console.log('错误信息:', error.message)
      ElMessage.error('请求配置错误: ' + error.message)
    }
  } finally {
    loading.value = false
  }
}

// 注册处理
const handleRegister = async () => {
  if (!registerFormRef.value) return
  
  try {
    await registerFormRef.value.validate()
    registerLoading.value = true
    
    // 构造注册数据，排除确认密码字段
    const { confirmPassword, ...registerData } = registerForm
    
    console.log('发送注册请求数据:', JSON.stringify(registerData))
    
    // 调用注册API
    const response = await authApi.register(registerData)
    
    console.log('注册API响应:', response)
    
    if (response.code === 200) {
      ElMessage.success('注册成功，请登录')
      registerDialogVisible.value = false
      
      // 自动填充用户名
      loginForm.username = registerForm.username
      loginForm.password = ''
    } else {
      console.error('注册失败，响应码:', response.code, '消息:', response.message)
      ElMessage.error(response.message || '注册失败')
    }
  } catch (error: any) {
    console.error('注册捕获错误:', error)
    
    if (error.response) {
      if (error.response.status === 400) {
        ElMessage.error(error.response.data?.message || '注册参数错误')
      } else if (error.response.status === 409) {
        ElMessage.error('用户名已存在')
      } else {
        ElMessage.error(`注册失败: ${error.response.status}`)
      }
    } else {
      ElMessage.error('网络错误，无法连接到服务器')
    }
  } finally {
    registerLoading.value = false
  }
}

// 处理忘记密码
// const handleResetPassword = async () => {
//   if (!forgotPasswordFormRef.value) return
  
//   try {
//     await forgotPasswordFormRef.value.validate()
//     resetLoading.value = true
    
//     console.log('发送重置密码请求:', forgotPasswordForm)
    
//     // 调用重置密码API
//     const response = await authApi.forgotPassword(forgotPasswordForm)
    
//     console.log('重置密码响应:', response)
    
//     if (response.code === 200) {
//       ElMessage.success('重置密码邮件已发送，请查收您的邮箱')
//       forgotPasswordVisible.value = false
//     } else {
//       ElMessage.error(response.message || '发送重置邮件失败')
//     }
//   } catch (error: any) {
//     console.error('重置密码错误:', error)
//     ElMessage.error('操作失败，请稍后重试')
//   } finally {
//     resetLoading.value = false
//   }
// }
</script>

<style scoped>
.login-container {
  position: fixed;
  top: 0;
  left: 0;
  width: 100vw;
  height: 100vh;
  display: flex;
  align-items: center;
  justify-content: center;
  overflow: hidden;
}

.login-background {
  position: absolute;
  top: 0;
  left: 0;
  width: 100%;
  height: 100%;
  background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
  z-index: 1;
}

.bg-animation {
  background-image: url('9deb8fd6d083e97f2b104b2751f63665.png');
  background-size: cover;
  background-position: center;
  width: 100%;
  height: 100%;
}

.login-card {
  position: relative;
  z-index: 2;
  width: 420px;
  padding: 40px;
  background: rgba(255, 255, 255, 0.95);
  backdrop-filter: blur(20px);
  border-radius: 20px;
  box-shadow: 
    0 20px 40px rgba(0, 0, 0, 0.1),
    inset 0 1px 0 rgba(255, 255, 255, 0.2);
  border: 1px solid rgba(255, 255, 255, 0.3);
}

.login-header {
  text-align: center;
  margin-bottom: 40px;
}

.logo {
  margin-bottom: 20px;
}

.login-header h1 {
  margin: 0 0 8px 0;
  font-size: 28px;
  font-weight: 700;
  color: #333;
  background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
  -webkit-background-clip: text;
  -webkit-text-fill-color: transparent;
  background-clip: text;
}

.login-header p {
  margin: 0;
  color: #666;
  font-size: 14px;
  font-weight: 500;
}

.login-form {
  margin-bottom: 30px;
}

.login-form :deep(.el-form-item) {
  margin-bottom: 24px;
}

.login-form :deep(.el-input__wrapper) {
  border-radius: 12px;
  box-shadow: 0 2px 8px rgba(0, 0, 0, 0.1);
  border: 1px solid rgba(0, 0, 0, 0.1);
  transition: all 0.3s ease;
}

.login-form :deep(.el-input__wrapper:hover) {
  box-shadow: 0 4px 12px rgba(0, 0, 0, 0.15);
}

.login-form :deep(.el-input__wrapper.is-focus) {
  box-shadow: 0 4px 12px rgba(102, 126, 234, 0.3);
  border-color: #667eea;
}

.login-options {
  display: flex;
  justify-content: space-between;
  align-items: center;
  width: 100%;
}

.login-button {
  width: 100%;
  height: 48px;
  border-radius: 12px;
  background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
  border: none;
  font-size: 16px;
  font-weight: 600;
  transition: all 0.3s ease;
  box-shadow: 0 4px 15px rgba(102, 126, 234, 0.3);
}

.login-button:hover {
  transform: translateY(-2px);
  box-shadow: 0 8px 25px rgba(102, 126, 234, 0.4);
}

.login-button:active {
  transform: translateY(0);
}

/* 注册链接样式 */
.register-link {
  text-align: center;
  margin-top: 16px;
  padding-top: 20px;
  border-top: 1px solid rgba(0, 0, 0, 0.1);
  color: #666;
  font-size: 14px;
}

.register-link span {
  margin-right: 8px;
}

.register-link .el-link {
  font-weight: 600;
}

/* 弹窗样式优化 */
:deep(.el-dialog) {
  border-radius: 16px;
  overflow: hidden;
}

:deep(.el-dialog__header) {
  padding: 20px;
  margin: 0;
  background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
}

:deep(.el-dialog__title) {
  color: white;
  font-weight: 600;
}

:deep(.el-dialog__headerbtn .el-dialog__close) {
  color: white;
}

:deep(.el-dialog__headerbtn:hover .el-dialog__close) {
  color: #e0e7ff;
}

:deep(.el-dialog__body) {
  padding: 30px 25px 10px;
}

:deep(.el-form-item__label) {
  font-weight: 500;
}

:deep(.el-dialog__footer) {
  padding: 20px;
  border-top: 1px solid #e4e7ed;
}

.dialog-footer {
  display: flex;
  justify-content: flex-end;
  gap: 12px;
}

/* 响应式设计 */
@media (max-width: 480px) {
  .login-card {
    width: 90vw;
    padding: 30px 20px;
    margin: 20px;
  }
  
  .login-header h1 {
    font-size: 24px;
  }
  
  :deep(.el-dialog) {
    width: 90vw !important;
    max-width: 400px;
  }
}
</style>