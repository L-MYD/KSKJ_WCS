import { defineConfig } from 'vite'
import vue from '@vitejs/plugin-vue'
import { resolve } from 'path'
import AutoImport from 'unplugin-auto-import/vite'
import Components from 'unplugin-vue-components/vite'
import { ElementPlusResolver } from 'unplugin-vue-components/resolvers'

export default defineConfig({
  plugins: [
    vue(),
    AutoImport({
      resolvers: [ElementPlusResolver()],
      imports: ['vue', 'vue-router', 'pinia'],
      dts: true
    }),
    Components({
      resolvers: [ElementPlusResolver()],
      dts: true
    })
  ],
  optimizeDeps: {
    include: [
      'element-plus/es',
      'element-plus/es/components/**/index',
      'element-plus/es/components/**/style/css'
    ],
    exclude: ['vue-demi']
  },
  resolve: {
    alias: {
      '@': resolve(__dirname, 'src')
    },
    extensions: ['.js', '.ts', '.vue', '.json', '.tsx', '.jsx']
  },
  base: './',
  build: {
    outDir: 'dist',
    assetsDir: 'assets'
  },
  server: {
    host: 'localhost',
    port: 8084,
    strictPort: true,
    proxy: {
      // nan_T 2026-12-14：开发环境代理到 KSKJ_WCS 后端，避免 Cookie/CORS 跨域问题
      // 默认指向正式部署地址，可用环境变量 VITE_API_TARGET 覆盖（如本地联调 http://localhost:5080）
      '/api': {
        target: process.env.VITE_API_TARGET || 'http://192.168.4.94:5080',
        changeOrigin: true
      }
    }
  }
})
