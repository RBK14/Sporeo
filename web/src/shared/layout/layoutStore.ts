import { create } from 'zustand'
import { persist } from 'zustand/middleware'

interface LayoutState {
  isSidebarCollapsed: boolean
  isMobileNavOpen: boolean
  toggleSidebarCollapsed: () => void
  setMobileNavOpen: (isOpen: boolean) => void
}

export const useLayoutStore = create<LayoutState>()(
  persist(
    (set) => ({
      isSidebarCollapsed: false,
      isMobileNavOpen: false,
      toggleSidebarCollapsed: () => set((state) => ({ isSidebarCollapsed: !state.isSidebarCollapsed })),
      setMobileNavOpen: (isMobileNavOpen) => set({ isMobileNavOpen }),
    }),
    {
      name: 'sporeo.layout',
      // Only the desktop collapse preference survives a reload – the mobile drawer always starts closed.
      partialize: ({ isSidebarCollapsed }) => ({ isSidebarCollapsed }),
    },
  ),
)
