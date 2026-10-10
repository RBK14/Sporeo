import { type ReactNode, useEffect, useRef, useState } from 'react'
import { InputAdornment, TextField } from '@mui/material'

const COMMIT_DELAY_MS = 300

const normalize = (text: string) => text.trim() || undefined

interface SearchFieldProps {
  // The committed value (e.g. from the URL); undefined means empty.
  value: string | undefined
  onChange: (value: string | undefined) => void
  label: string
  maxLength?: number
  startIcon?: ReactNode
  minWidth?: number
}

// Text filter that commits its value only after typing pauses, so every keystroke does not hit the API.
export const SearchField = ({ value, onChange, label, maxLength, startIcon, minWidth = 200 }: SearchFieldProps) => {
  const [text, setText] = useState(value ?? '')
  const [syncedValue, setSyncedValue] = useState(value)
  const commitTimeout = useRef<number | undefined>(undefined)

  // An outside change (clearing filters, history navigation) replaces the text; an own commit already matches it.
  if (value !== syncedValue) {
    setSyncedValue(value)
    if (value !== normalize(text)) {
      setText(value ?? '')
    }
  }

  useEffect(() => () => window.clearTimeout(commitTimeout.current), [])

  return (
    <TextField
      size="small"
      label={label}
      value={text}
      onChange={(event) => {
        const next = event.target.value
        setText(next)
        window.clearTimeout(commitTimeout.current)
        commitTimeout.current = window.setTimeout(() => onChange(normalize(next)), COMMIT_DELAY_MS)
      }}
      sx={{ minWidth, flex: `1 1 ${minWidth}px`, maxWidth: 360 }}
      slotProps={{
        htmlInput: { maxLength },
        input: startIcon ? { startAdornment: <InputAdornment position="start">{startIcon}</InputAdornment> } : undefined,
      }}
    />
  )
}
