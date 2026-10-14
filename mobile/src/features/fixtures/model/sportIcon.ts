// The API only gives a sport's display name, so the icon is matched by keyword (English or Polish).
const SPORT_ICONS: [keywords: string[], icon: string][] = [
  [['basket', 'kosz'], 'basketball'],
  [['volley', 'siatk'], 'volleyball'],
  [['handball', 'ręczn'], 'handball'],
  [['hockey', 'hokej'], 'hockey-puck'],
  [['tennis', 'tenis'], 'tennis'],
  [['motor', 'formula', 'racing', 'wyści', 'żużel', 'speedway'], 'racing-helmet'],
  [['football', 'soccer', 'piłka', 'nożn'], 'soccer'],
]

const FALLBACK_ICON = 'trophy-outline'

export const sportIcon = (sportName: string): string => {
  const name = sportName.toLowerCase()
  return SPORT_ICONS.find(([keywords]) => keywords.some((keyword) => name.includes(keyword)))?.[1] ?? FALLBACK_ICON
}
