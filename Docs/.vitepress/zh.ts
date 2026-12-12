import type { DefaultTheme } from 'vitepress'

export const zhThemeConfig: DefaultTheme.Config = {
  outline: {
    label: '页面导航'
  },
  docFooter: {
    prev: '上一页',
    next: '下一页'
  },
  lastUpdated: {
    text: '最后更新于'
  },
  notFound: {
    title: '页面未找到',
    quote: '抱歉，您访问的页面不存在或已被移动。',
    linkLabel: '返回首页',
    linkText: '返回首页'
  },
  darkModeSwitchLabel: '主题',
  lightModeSwitchTitle: '切换到浅色模式',
  darkModeSwitchTitle: '切换到深色模式',
  sidebarMenuLabel: '菜单',
  returnToTopLabel: '回到顶部',
  langMenuLabel: '多语言',
  search: {
    provider: 'local',
    options: {
      translations: {
        button: {
          buttonText: '搜索',
          buttonAriaLabel: '搜索'
        },
        modal: {
          noResultsText: '无法找到相关结果',
          resetButtonTitle: '清除查询条件',
          footer: {
            selectText: '选择',
            navigateText: '切换'
          }
        }
      }
    }
  }
}
