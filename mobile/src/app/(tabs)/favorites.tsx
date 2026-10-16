import { useTranslation } from 'react-i18next'

import { ComingSoon } from '@/shared/components/ComingSoon'

export default function FavoritesScreen() {
  const { t } = useTranslation()

  return (
    <ComingSoon
      icon="heart-outline"
      title={t('common.comingSoon.favoritesTitle')}
      description={t('common.comingSoon.favorites')}
    />
  )
}
