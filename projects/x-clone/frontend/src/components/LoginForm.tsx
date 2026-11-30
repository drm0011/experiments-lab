import { FormEvent, useState } from 'react'
import { ApiError, login } from '../api'
import { Session } from '../types'

function LoginForm({ onLoggedIn }: { onLoggedIn: (session: Session, token: string) => void }) {
  const [username, setUsername] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  const handleSubmit = async (event: FormEvent) => {
    event.preventDefault()
    setError('')
    setBusy(true)
    try {
      const data = await login(username, password)
      onLoggedIn({ username: data.username, email: data.email }, data.token)
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Cannot reach the identity service.')
    } finally {
      setBusy(false)
    }
  }

  return (
    <form className="card" onSubmit={handleSubmit}>
      <label>
        Username
        <input value={username} onChange={e => setUsername(e.target.value)} required />
      </label>
      <label>
        Password
        <input
          type="password"
          value={password}
          onChange={e => setPassword(e.target.value)}
          required
        />
      </label>
      {error && <p className="error">{error}</p>}
      <button type="submit" disabled={busy}>{busy ? 'Logging in…' : 'Log in'}</button>
    </form>
  )
}

export default LoginForm
