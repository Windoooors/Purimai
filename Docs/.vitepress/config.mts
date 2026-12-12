import { cpSync, existsSync } from 'node:fs'
import path from 'node:path'
import { fileURLToPath, URL } from 'node:url'
import { defineConfig, type HeadConfig } from 'vitepress'
import { zhThemeConfig } from './zh.ts'

const SITE_ORIGIN = 'https://purimai.setchin.com'
const NOINDEX_PAGES = new Set(['404.md', 'puriskin.md'])

function toCanonicalUrl(relativePage: string): string {
  const cleanPath = relativePage
    .replace(/(^|\/)index\.md$/, '$1')
    .replace(/\.md$/, '')
  return cleanPath ? `${SITE_ORIGIN}/${cleanPath}` : `${SITE_ORIGIN}/`
}

// https://vitepress.dev/reference/site-config
export default defineConfig({
  cleanUrls: true,
  lastUpdated: true,
  sitemap: {
    hostname: SITE_ORIGIN,
    transformItems(items) {
      return items.filter((item) => item.url !== 'puriskin' && item.url !== '/puriskin')
    }
  },

  lang: 'zh-CN',
  head: [
    ['link', { rel: 'icon', type: 'image/png', href: '/assets/icons/icon.png' }]
  ],
  title: 'Purimai',
  description: 'Purimai 是一款更接近旧框手感的跨平台舞萌（maimai）模拟器，支持 iOS、Android 与 HarmonyOS NEXT，兼容 MajdataPlay 皮肤与自定义谱面导入。',

  transformHead({ page, title, description }) {
    const extraHead: HeadConfig[] = []

    if (NOINDEX_PAGES.has(page)) {
      extraHead.push(['meta', { name: 'robots', content: 'noindex, follow' }])
      return extraHead
    }

    const canonicalUrl = toCanonicalUrl(page)
    const isHome = page === 'index.md'
    const ogImage = `${SITE_ORIGIN}/assets/icons/foreground.png`

    extraHead.push(
      ['link', { rel: 'canonical', href: canonicalUrl }],
      ['meta', { property: 'og:type', content: isHome ? 'website' : 'article' }],
      ['meta', { property: 'og:site_name', content: 'Purimai' }],
      ['meta', { property: 'og:locale', content: 'zh_CN' }],
      ['meta', { property: 'og:title', content: title }],
      ['meta', { property: 'og:description', content: description }],
      ['meta', { property: 'og:url', content: canonicalUrl }],
      ['meta', { property: 'og:image', content: ogImage }],
      ['meta', { property: 'og:image:alt', content: 'Purimai 舞萌模拟器图标' }],
      ['meta', { name: 'twitter:card', content: 'summary' }],
      ['meta', { name: 'twitter:title', content: title }],
      ['meta', { name: 'twitter:description', content: description }],
      ['meta', { name: 'twitter:image', content: ogImage }]
    )

    if (isHome) {
      const jsonLd = {
        '@context': 'https://schema.org',
        '@graph': [
          {
            '@type': 'WebSite',
            name: 'Purimai',
            url: `${SITE_ORIGIN}/`,
            inLanguage: 'zh-CN',
            description
          },
          {
            '@type': 'SoftwareApplication',
            name: 'Purimai',
            applicationCategory: 'GameApplication',
            operatingSystem: 'iOS, Android, HarmonyOS NEXT',
            offers: {
              '@type': 'Offer',
              price: '0',
              priceCurrency: 'CNY'
            },
            downloadUrl: 'https://github.com/Windoooors/Purimai/releases',
            url: `${SITE_ORIGIN}/`,
            image: ogImage,
            description
          }
        ]
      }
      extraHead.push([
        'script',
        { type: 'application/ld+json' },
        JSON.stringify(jsonLd)
      ])
    }

    return extraHead
  },

  transformHtml(code, _id, { page }) {
    if (page === '404.md') {
      return code.replace(
        '<div id="app"></div>',
        '<div id="app"></div><noscript><main style="padding:4rem 1.5rem;text-align:center;"><h1>404 - 页面未找到</h1><p>抱歉，您访问的页面不存在。</p><p><a href="/">返回 Purimai 首页</a></p></main></noscript>'
      )
    }
    return code
  },

  buildEnd(siteConfig) {
    const srcAssetsDir = path.resolve(siteConfig.srcDir, 'assets')
    const outAssetsDir = path.resolve(siteConfig.outDir, 'assets')
    if (existsSync(srcAssetsDir)) {
      cpSync(srcAssetsDir, outAssetsDir, {
        recursive: true,
        filter: (src) => !path.basename(src).startsWith('.')
      })
    }
  },

  vite: {
    resolve: {
      alias: [
        {
          find: /^.*\/VPTeamMembersItem\.vue$/,
          replacement: fileURLToPath(
            new URL('./theme/components/VPTeamMembersItem.vue', import.meta.url)
          )
        },
        {
          find: /^.*\/VPDocFooterLastUpdated\.vue$/,
          replacement: fileURLToPath(
            new URL('./theme/components/VPDocFooterLastUpdated.vue', import.meta.url)
          )
        }
      ]
    }
  },

  themeConfig: {
    ...zhThemeConfig,

    // https://vitepress.dev/reference/default-theme-config
    logo: {
      src: '/assets/icons/icon.png',
      alt: 'Purimai 图标',
      width: 24,
      height: 24
    },

    nav: [
      { text: '主页', link: '/' },
      { text: '快速开始', link: '/get-started' },
      { text: '导入指南', link: '/import' },
      { text: '开发团队', link: '/team' }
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
    ]
  }
})
