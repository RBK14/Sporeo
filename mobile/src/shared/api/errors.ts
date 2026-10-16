import axios from 'axios'

// The request never reached the server – no connection (a timeout has its own code, ECONNABORTED).
export const isNetworkError = (error: unknown): boolean =>
  axios.isAxiosError(error) && !error.response && error.code === axios.AxiosError.ERR_NETWORK
