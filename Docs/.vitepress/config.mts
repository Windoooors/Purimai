import { defineConfig } from 'vitepress'
import { zhThemeConfig } from './zh'

// https://vitepress.dev/reference/site-config
export default defineConfig({
  cleanUrls: true,
  sitemap: {
    hostname: 'https://purimai.setchin.com'
  },

  lang: 'zh-CN',
  head: [['link', { rel: 'icon', href: '/assets/icons/icon.png' }]],
  title: 'Purimai',
  description: '更接近旧框手感的舞萌模拟器',
  themeConfig: {
    ...zhThemeConfig,
    	
    // https://vitepress.dev/reference/default-theme-config
    logo: '/assets/icons/icon.png',

    nav: [
      { text: '主页', link: '/' },
      { text: '快速开始', link: '/get-started' }
    ],

    sidebar: [
      {
        items: [
          { text: '安装', link: '/get-started' },
          { text: '导入谱面和主题', link: '/import' },
          { text: '主题文件', link: '/puriskin' },
	  { text: '开发团队', link: '/team' }
        ]
      }
    ],

    socialLinks: [
      { icon: 'github', link: 'https://github.com/Windoooors/Purimai' }
    ],
  }
})
