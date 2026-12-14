<template>
  <div class="users-container">
    <el-card>
      <template #header>
        <div class="card-header">
          <span>用户管理</span>
          <el-button type="primary" @click="handleAddUser">
            <el-icon><Plus /></el-icon>
            添加用户
          </el-button>
        </div>
      </template>

      <div class="search-area">
        <el-input
          v-model="searchQuery"
          placeholder="搜索用户名"
          style="width: 220px;"
          clearable
          @clear="handleSearch"
          @keyup.enter="handleSearch"
        />
        <el-button type="primary" @click="handleSearch">搜索</el-button>
      </div>

      <el-table :data="filteredUserList" v-loading="loading">
        <el-table-column type="index" label="序号" width="70" />
        <el-table-column prop="userName" label="用户名" min-width="150" />
        <el-table-column label="角色" width="120">
          <template #default="{ row }">
            <el-tag :type="getRoleType(row.userRole)" size="small">{{ getRoleText(row.userRole) }}</el-tag>
          </template>
        </el-table-column>
        <el-table-column label="状态" width="100">
          <template #default="{ row }">
            <el-tag :type="isActive(row) ? 'success' : 'info'" size="small">
              {{ isActive(row) ? '启用' : '禁用' }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="lastLoginTime" label="最后登录" width="180">
          <template #default="{ row }">{{ formatTime(row.lastLoginTime) }}</template>
        </el-table-column>
        <el-table-column label="操作" width="200" fixed="right">
          <template #default="{ row }">
            <el-button size="small" @click="handleEdit(row)">编辑</el-button>
            <el-button size="small" type="danger" @click="handleDelete(row)" v-if="row.userName !== 'admin'">
              删除
            </el-button>
          </template>
        </el-table-column>
      </el-table>
    </el-card>

    <!-- 添加/编辑用户 -->
    <el-dialog v-model="dialogVisible" :title="dialogTitle" width="500px" @closed="resetForm">
      <el-form ref="userFormRef" :model="userForm" :rules="rules" label-width="90px">
        <el-form-item label="用户名" prop="username">
          <el-input v-model="userForm.username" :disabled="isEdit" placeholder="请输入用户名" />
        </el-form-item>
        <el-form-item label="角色" prop="roleid">
          <el-select v-model="userForm.roleid" placeholder="请选择角色" style="width: 100%;">
            <el-option label="管理员" :value="0" />
            <el-option label="操作员" :value="1" />
            <el-option label="观察员" :value="2" />
          </el-select>
        </el-form-item>
        <el-form-item label="状态" prop="isActive">
          <el-switch v-model="userForm.isActive" active-value="1" inactive-value="0" active-text="启用" inactive-text="禁用" />
        </el-form-item>
        <el-form-item v-if="!isEdit" label="密码" prop="password">
          <el-input v-model="userForm.password" type="password" show-password placeholder="请输入密码" />
        </el-form-item>
        <el-form-item v-if="!isEdit" label="确认密码" prop="confirmPassword">
          <el-input v-model="userForm.confirmPassword" type="password" show-password placeholder="请确认密码" />
        </el-form-item>
      </el-form>
      <template #footer>
        <span class="dialog-footer">
          <el-button @click="dialogVisible = false">取消</el-button>
          <el-button type="primary" @click="handleSubmit" :loading="submitting">确认</el-button>
        </span>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, computed, onMounted } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import type { FormInstance, FormRules } from 'element-plus'
import { Plus } from '@element-plus/icons-vue'
import { authApi } from '@/api'

interface UserRow {
  id?: number
  userName?: string
  userRole?: string
  isActive?: string | boolean
  lastLoginTime?: string
}

interface UserForm {
  id?: number
  username: string
  roleid: number
  isActive: string
  password: string
  confirmPassword: string
}

const loading = ref(false)
const dialogVisible = ref(false)
const isEdit = ref(false)
const submitting = ref(false)
const userFormRef = ref<FormInstance>()
const userList = ref<UserRow[]>([])
const searchQuery = ref('')

const initUserForm = (): UserForm => ({
  username: '',
  roleid: 1,
  isActive: '1',
  password: '',
  confirmPassword: ''
})

const userForm = reactive<UserForm>(initUserForm())

const rules: FormRules = {
  username: [
    { required: true, message: '请输入用户名', trigger: 'blur' },
    { min: 3, max: 20, message: '长度在 3 到 20 个字符', trigger: 'blur' },
    {
      validator: (_, value, callback) => {
        if (!/^[a-zA-Z0-9_]+$/.test(value)) {
          callback(new Error('只能包含字母、数字和下划线'))
        } else {
          callback()
        }
      },
      trigger: 'blur'
    }
  ],
  roleid: [{ required: true, message: '请选择角色', trigger: 'change' }],
  password: [
    { required: true, message: '请输入密码', trigger: 'blur' },
    { min: 6, max: 20, message: '密码长度在 6 到 20 个字符', trigger: 'blur' }
  ],
  confirmPassword: [
    { required: true, message: '请确认密码', trigger: 'blur' },
    {
      validator: (_, value, callback) => {
        if (value !== userForm.password) {
          callback(new Error('两次输入的密码不一致'))
        } else {
          callback()
        }
      },
      trigger: 'blur'
    }
  ]
}

const dialogTitle = computed(() => (isEdit.value ? '编辑用户' : '添加用户'))

const filteredUserList = computed(() => {
  const query = searchQuery.value.trim().toLowerCase()
  if (!query) return userList.value
  return userList.value.filter(user => (user.userName || '').toLowerCase().includes(query))
})

const getRoleText = (role?: string) => {
  const map: Record<string, string> = { '0': '管理员', '1': '操作员', '2': '观察员' }
  return map[role ?? ''] || `角色${role ?? '-'}`
}

const getRoleType = (role?: string) => {
  const map: Record<string, string> = { '0': 'danger', '1': 'warning', '2': 'info' }
  return map[role ?? ''] || 'info'
}

const isActive = (row: UserRow) => row.isActive === true || row.isActive === '1' || row.isActive === 'true'

const formatTime = (time?: string) => {
  if (!time) return '-'
  return time.replace('T', ' ').substring(0, 19)
}

const loadUserList = async () => {
  loading.value = true
  try {
    const response = await authApi.getList()
    userList.value = response.data || []
  } catch (error: any) {
    console.error('获取用户列表失败:', error)
    ElMessage.error(error?.response?.data?.message || '获取用户列表失败')
  } finally {
    loading.value = false
  }
}

const handleSearch = () => {
  // 前端过滤
}

const handleAddUser = () => {
  isEdit.value = false
  resetForm()
  dialogVisible.value = true
}

const handleEdit = (user: UserRow) => {
  isEdit.value = true
  Object.assign(userForm, {
    id: user.id,
    username: user.userName || '',
    roleid: Number(user.userRole ?? 2),
    isActive: isActive(user) ? '1' : '0',
    password: '',
    confirmPassword: ''
  })
  dialogVisible.value = true
}

const handleDelete = async (user: UserRow) => {
  try {
    await ElMessageBox.confirm(`确定要删除用户 "${user.userName}" 吗？此操作不可恢复。`, '确认删除', {
      confirmButtonText: '确定',
      cancelButtonText: '取消',
      type: 'warning'
    })
    await authApi.delete(user.id as number)
    ElMessage.success('删除成功')
    loadUserList()
  } catch (error: any) {
    if (error !== 'cancel') {
      ElMessage.error(error?.response?.data?.message || '删除失败')
    }
  }
}

const resetForm = () => {
  Object.assign(userForm, initUserForm())
  userFormRef.value?.clearValidate()
}

const handleSubmit = async () => {
  if (!userFormRef.value) return
  try {
    await userFormRef.value.validate()
    submitting.value = true
    if (isEdit.value) {
      await authApi.update({
        Id: userForm.id,
        UserName: userForm.username,
        UserRole: String(userForm.roleid),
        IsActive: userForm.isActive
      })
      ElMessage.success('更新成功')
    } else {
      await authApi.register({
        username: userForm.username,
        password: userForm.password,
        userrole: String(userForm.roleid)
      })
      ElMessage.success('添加成功')
    }
    dialogVisible.value = false
    loadUserList()
  } catch (error: any) {
    ElMessage.error(error?.response?.data?.message || error?.message || '操作失败')
  } finally {
    submitting.value = false
  }
}

onMounted(() => {
  loadUserList()
})
</script>

<style scoped>
.users-container { padding: 20px; }
.card-header { display: flex; justify-content: space-between; align-items: center; }
.search-area { display: flex; align-items: center; gap: 10px; margin-bottom: 16px; }
</style>
