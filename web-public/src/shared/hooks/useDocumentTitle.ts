import { useEffect } from 'react'

const APP_NAME = 'Sporeo'

// Title of the browser tab: the page title next to the app name, or the app name alone (the home page).
export const useDocumentTitle = (title?: string) => {
  useEffect(() => {
    document.title = title ? `${title} · ${APP_NAME}` : APP_NAME
  }, [title])
}
