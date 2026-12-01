// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { create } from 'zustand'
import { persist } from 'zustand/middleware'

// A TopBar text set by a page, tagged with the path it belongs to, so the next page never shows it – even before
// the setting page's cleanup has run.
export interface PageText {
  pathname: string
  text: string
}

interface LayoutState {
  isSidebarCollapsed: boolean
  isMobileNavOpen: boolean
  pageTitle?: PageText
  pageSubtitle?: PageText
  toggleSidebarCollapsed: () => void
  setMobileNavOpen: (isOpen: boolean) => void
  setPageTitle: (title?: PageText) => void
  setPageSubtitle: (subtitle?: PageText) => void
}

export const useLayoutStore = create<LayoutState>()(
  persist(
    (set) => ({
      isSidebarCollapsed: false,
      isMobileNavOpen: false,
      toggleSidebarCollapsed: () => set((state) => ({ isSidebarCollapsed: !state.isSidebarCollapsed })),
      setMobileNavOpen: (isMobileNavOpen) => set({ isMobileNavOpen }),
      setPageTitle: (pageTitle) => set({ pageTitle }),
      setPageSubtitle: (pageSubtitle) => set({ pageSubtitle }),
    }),
    {
      name: 'sporeo.layout',
      // Only the desktop collapse preference survives a reload – the mobile drawer always starts closed.
      partialize: ({ isSidebarCollapsed }) => ({ isSidebarCollapsed }),
    },
  ),
)
