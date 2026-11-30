export type RegisterResponse = {
  id: string
  username: string
  email: string
  token: string
}

export type LoginResponse = {
  id: string
  username: string
  email: string
  token: string
}

export type Session = {
  username: string
  email: string
}

export type MeResponse = {
  id: string
  username: string
  email: string
}

export type PostResponse = {
  id: string
  authorId: string
  content: string
  createdAt: string
}
