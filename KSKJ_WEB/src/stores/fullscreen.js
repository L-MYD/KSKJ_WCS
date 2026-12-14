import { defineStore } from 'pinia'

export const useFullscreenStore = defineStore('fullscreen', {
  state: () => ({
    isFullscreen: false
  }),
  actions: {
    setFullscreen(value) {
      this.isFullscreen = value
    },
    toggleFullscreen() {
      this.isFullscreen = !this.isFullscreen
    }
  }
})