import { LoginResponse, MeResponse, RegisterResponse } from './types'

const IDENTITY_URL = import.meta.env.VITE_IDENTITY_URL ?? 'http://localhost:8091'

export class ApiError extends Error {
  status: number

  constructor(status: number, message: string) {
    super(message)
    this.name = 'ApiError'
    this.status = status
  }
}

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const response = await fetch(`${IDENTITY_URL}${path}`, init)
  if (!response.ok) {
    const body = await response.json().catch(() => ({}))
    throw new ApiError(
      response.status,
      body.error ?? body.title ?? `Request failed (${response.status})`,
    )
  }
  return response.json() as Promise<T>
}

export function register(username: string, email: string, password: string): Promise<RegisterResponse> {
  return request('/register', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ username, email, password }),
  })
}

export function login(username: string, password: string): Promise<LoginResponse> {
  return request('/login', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ username, password }),
  })
}

export function me(token: string): Promise<MeResponse> {
  return request('/me', {
    headers: { Authorization: `Bearer ${token}` },
  })
}
