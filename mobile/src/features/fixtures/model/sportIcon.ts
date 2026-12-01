// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

// The API only gives a sport's English display name, so the icon is matched by keyword.
const SPORT_ICONS: [keywords: string[], icon: string][] = [
  [['basket'], 'basketball'],
  [['volley'], 'volleyball'],
  [['handball'], 'handball'],
  [['hockey'], 'hockey-puck'],
  [['tennis'], 'tennis'],
  [['motor', 'formula', 'racing', 'speedway'], 'racing-helmet'],
  [['football', 'soccer'], 'soccer'],
]

const FALLBACK_ICON = 'trophy-outline'

// Every icon sportIcon can return – the map pre-renders them as marker images.
export const SPORT_ICON_NAMES = [...SPORT_ICONS.map(([, icon]) => icon), FALLBACK_ICON]

export const sportIcon = (sportName: string): string => {
  const name = sportName.toLowerCase()
  return SPORT_ICONS.find(([keywords]) => keywords.some((keyword) => name.includes(keyword)))?.[1] ?? FALLBACK_ICON
}
