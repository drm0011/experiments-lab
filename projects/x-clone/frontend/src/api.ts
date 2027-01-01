import { LoginResponse, MeResponse, PostResponse, RegisterResponse } from './types'

const IDENTITY_URL = import.meta.env.VITE_IDENTITY_URL ?? 'http://localhost:8091'
const POSTS_URL = import.meta.env.VITE_POSTS_URL ?? 'http://localhost:8092'

export class ApiError extends Error {
  status: number

  constructor(status: number, message: string) {
    super(message)
    this.name = 'ApiError'
    this.status = status
  }
}

async function request<T>(baseUrl: string, path: string, init?: RequestInit): Promise<T> {
  const response = await fetch(`${baseUrl}${path}`, init)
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
  return request(IDENTITY_URL, '/register', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ username, email, password }),
  })
}

export function login(username: string, password: string): Promise<LoginResponse> {
  return request(IDENTITY_URL, '/login', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ username, password }),
  })
}

export function me(token: string): Promise<MeResponse> {
  return request(IDENTITY_URL, '/me', {
    headers: { Authorization: `Bearer ${token}` },
  })
}

export function createPost(content: string, token: string): Promise<PostResponse> {
  return request(POSTS_URL, '/posts', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${token}` },
    body: JSON.stringify({ content }),
  })
}

export function listPosts(token: string): Promise<PostResponse[]> {
  return request(POSTS_URL, '/posts', {
    headers: { Authorization: `Bearer ${token}` },
  })
}
