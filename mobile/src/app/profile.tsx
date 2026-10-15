import { router } from 'expo-router'
import { useTranslation } from 'react-i18next'

import { ComingSoon } from '@/shared/components/ComingSoon'

export default function ProfileScreen() {
  const { t } = useTranslation()

  return (
    <ComingSoon
      icon="account-outline"
      title={t('common.comingSoon.profileTitle')}
      description={t('common.comingSoon.profile')}
      onBack={router.back}
    />
  )
}
