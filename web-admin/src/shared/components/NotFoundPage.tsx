// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useTranslation } from 'react-i18next'
import { createLink } from '@tanstack/react-router'
import { Button } from '@mui/material'
import SearchOffIcon from '@mui/icons-material/SearchOff'

import { PagePlaceholder } from './PagePlaceholder'

const ButtonLink = createLink(Button)

export const NotFoundPage = () => {
  const { t } = useTranslation()

  return (
    <PagePlaceholder
      icon={SearchOffIcon}
      title={t('layout.notFound.title')}
      message={t('layout.notFound.message')}
      action={
        <ButtonLink to="/" variant="contained" disableElevation sx={{ mt: 2 }}>
          {t('layout.notFound.backToDashboard')}
        </ButtonLink>
      }
    />
  )
}
