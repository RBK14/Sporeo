// Metro resolves static assets to an opaque numeric asset id.
declare module '*.png' {
  const asset: number
  export default asset
}

declare module '*.jpg' {
  const asset: number
  export default asset
}
