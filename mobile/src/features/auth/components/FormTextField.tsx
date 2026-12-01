// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type Ref } from 'react'
import { type Control, Controller, type FieldValues, type Path } from 'react-hook-form'
import { StyleSheet, type TextInputInstance, View } from 'react-native'
import { HelperText, TextInput, type TextInputProps } from 'react-native-paper'
import { useTranslation } from 'react-i18next'

import { fieldErrorText } from '@/shared/utils/fieldErrorText'

// The handles Paper's TextInput exposes. Built from the React Native instance: Paper's own ref type resolves to
// unknown under the strict React Native types.
export type FormTextInputRef = Pick<TextInputInstance, 'focus' | 'blur' | 'clear' | 'isFocused'>

interface FormTextFieldProps<TValues extends FieldValues> extends Omit<
  TextInputProps,
  'value' | 'onChangeText' | 'onBlur' | 'error' | 'ref'
> {
  control: Control<TValues>
  name: Path<TValues>
  // Shown under the field while it has no error, e.g. the password rules.
  helperText?: string
  // To move the focus here from the previous field's keyboard action.
  inputRef?: Ref<FormTextInputRef>
}

// A text field of a react-hook-form form: the error of its rule (zod or the server's field error) shows under it,
// in place of its hint.
export function FormTextField<TValues extends FieldValues>({
  control,
  name,
  helperText,
  inputRef,
  ...inputProps
}: FormTextFieldProps<TValues>) {
  const { t } = useTranslation()

  return (
    <Controller
      name={name}
      control={control}
      render={({ field, fieldState }) => {
        const errorText = fieldErrorText(t, fieldState.error?.message)
        const text = errorText ?? helperText

        return (
          <View>
            <TextInput
              mode="outlined"
              {...inputProps}
              // Typed as unknown: Paper's ref type has unknown members (see FormTextInputRef).
              ref={(handles: unknown) => {
                const instance = handles as FormTextInputRef | null
                field.ref(instance)

                if (typeof inputRef === 'function') {
                  inputRef(instance)
                } else if (inputRef) {
                  inputRef.current = instance
                }
              }}
              value={field.value}
              onChangeText={field.onChange}
              onBlur={field.onBlur}
              error={errorText !== undefined}
            />
            {text && (
              <HelperText type={errorText ? 'error' : 'info'} visible style={styles.helper}>
                {text}
              </HelperText>
            )}
          </View>
        )
      }}
    />
  )
}

const styles = StyleSheet.create({
  helper: {
    paddingHorizontal: 4,
  },
})
