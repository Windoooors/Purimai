---
layout: page
title: 开发团队
description: 了解 Purimai 舞萌模拟器的开发团队成员以及内置歌曲与谱面设计的特别鸣谢名单。
---

<script setup>
import {
  VPTeamPage,
  VPTeamPageTitle,
  VPTeamMembers,
  VPTeamPageSection
} from 'vitepress/theme'

const members = [
  {
    avatar: 'https://q1.qlogo.cn/g?b=qq&nk=2794813909&s=640',
    name: 'Setchin',
    title: '代码编写及美术和音效设计',
    links: [
      { icon: 'github', link: 'https://github.com/Windoooors' },
      { icon: 'bilibili', link: 'https://space.bilibili.com/37387812' } 
    ]
  },
]

const external_members = [
  {
    avatar: 'https://i2.hdslb.com/bfs/face/8249ec73c63e2afa8386fc2af0914a21e070dbb3.jpg',
    name: '小乌蔚锭',
    title: '内置歌曲谱面设计',
    links: [
      { icon: 'bilibili', link: 'https://space.bilibili.com/399440981' }
    ]
  },
  {
    avatar: 'https://i2.hdslb.com/bfs/face/fcb59981ca8074ac10b4fdb6b88b496e9769aa55.jpg',
    name: 'Chikanya（敲萌的千歌酱）',
    title: '提供歌曲《雨氷》',
    links: [
      { icon: 'bilibili', link: 'https://space.bilibili.com/356148125' }
    ]
  }
]

</script>

<VPTeamPage>
  <VPTeamPageTitle>
    <template #title>开发团队</template>
  </VPTeamPageTitle>
  <VPTeamMembers size="medium" :members="members" />
  <VPTeamPageSection>
    <template #title>特别鸣谢</template>
    <template #members>
      <VPTeamMembers size="medium" :members="external_members" />
    </template>
  </VPTeamPageSection>
</VPTeamPage>
