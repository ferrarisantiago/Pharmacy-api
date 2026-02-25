import { apiFetch } from './http'

export type AuthRole = 'Pharmacist' | 'Storage' | 'Supervisor'

export interface LoginRequest {
  email: string
  password: string
}

export interface LoginResponse {
  token: string
  role: AuthRole
  email: string
}

export interface MeResponse {
  email: string
  role: AuthRole
}

export function loginApi(payload: LoginRequest) {
  return apiFetch<LoginResponse>('/api/auth/login', {
    method: 'POST',
    body: JSON.stringify(payload),
  })
}
