import { dashboardApi, agvApi } from '@/api'

/**
 * 测试Mock API是否正常工作
 */
export const testMockAPI = async () => {
  console.log('🧪 开始Mock API测试...')
  
  const tests = [
    {
      name: '仪表盘统计',
      test: () => dashboardApi.getStats()
    },
    {
      name: 'AGV列表',
      test: () => agvApi.getList()
    },
    {
      name: 'AGV详情',
      test: () => agvApi.getDetail('AGV-001')
    },
    {
      name: 'AGV实时状态',
      // nan_T 2026-09-24: getRealTimeStatus 参数为 number 类型
      test: () => agvApi.getRealTimeStatus(1)
    }
  ]
  
  const results = []
  
  for (const { name, test } of tests) {
    try {
      console.log(`🔍 测试 ${name}...`)
      const response = await test()
      console.log(`✅ ${name} 测试成功:`, response)
      results.push({ name, success: true, data: response })
    } catch (error) {
      console.error(`❌ ${name} 测试失败:`, error)
      results.push({ name, success: false, error })
    }
  }
  
  const successCount = results.filter(r => r.success).length
  const totalCount = results.length
  
  console.log(`📊 Mock API测试完成: ${successCount}/${totalCount} 成功`)
  
  if (successCount === totalCount) {
    console.log('🎉 所有Mock API测试通过！')
  } else {
    console.warn('⚠️ 部分Mock API测试失败，请检查配置')
  }
  
  return results
}

/**
 * 在浏览器控制台中运行Mock测试
 * 使用方法: 在浏览器控制台中输入 window.testMock()
 */
if (typeof window !== 'undefined') {
  (window as any).testMock = testMockAPI
}

// Mock API测试
console.log('🧪 开始测试Mock API...')

// 测试AGV列表API
const testAGVListAPI = async () => {
  try {
    console.log('📋 测试AGV列表API（无参数）...')
    const response1 = await agvApi.getList()
    console.log('✅ 无参数请求成功:', response1)

    console.log('📋 测试AGV列表API（带参数）...')
    const response2 = await agvApi.getList({
      page: 1,
      pageSize: 5,
      status: 'online',
      keyword: 'AGV'
    })
    console.log('✅ 带参数请求成功:', response2)

    console.log('📋 测试AGV列表API（分页参数）...')
    const response3 = await agvApi.getList({
      page: 2,
      pageSize: 3
    })
    console.log('✅ 分页请求成功:', response3)

  } catch (error) {
    console.error('❌ AGV列表API测试失败:', error)
  }
}

// 延迟执行测试，确保Mock已经初始化
setTimeout(() => {
  testAGVListAPI()
}, 1000)

export default {} 