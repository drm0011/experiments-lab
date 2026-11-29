import { useEffect, useState } from 'react'
import { MeResponse, Session } from '../types'

const IDENTITY_URL = import.meta.env.VITE_IDENTITY_URL ?? 'http://localhost:8091'

function Profile({ session, onSessionExpired }: { session: Session; onSessionExpired: () => void }) {
  const [profile, setProfile] = useState<MeResponse | null>(null)
  const [error, setError] = useState('')

  useEffect(() => {
    let cancelled = false
    const token = localStorage.getItem('token')

    const load = async () => {
      try {
        const response = await fetch(`${IDENTITY_URL}/me`, {
          headers: { Authorization: `Bearer ${token}` },
        })
        if (response.status === 401) {
          onSessionExpired()
          return
        }
        if (!response.ok) {
          setError(`Profile request failed (${response.status})`)
          return
        }
        const data: MeResponse = await response.json()
        if (!cancelled) {
          setProfile(data)
        }
      } catch {
        setError('Cannot reach the identity service.')
      }
    }

    load()
    return () => {
      cancelled = true
    }
  }, [session, onSessionExpired])

  if (error) {
    return <p className="error">{error}</p>
  }

  if (!profile) {
    return <p className="muted">Loading profile…</p>
  }

  return (
    <dl className="profile">
      <div><dt>User id</dt><dd>{profile.id}</dd></div>
      <div><dt>Username</dt><dd>{profile.username}</dd></div>
      <div><dt>Email</dt><dd>{profile.email}</dd></div>
    </dl>
  )
}

export default Profile
