import { useEffect, useState } from 'react'
import { ApiError, me } from '../api'
import { MeResponse, Session } from '../types'

function Profile({ session, onSessionExpired }: { session: Session; onSessionExpired: () => void }) {
  const [profile, setProfile] = useState<MeResponse | null>(null)
  const [error, setError] = useState('')

  useEffect(() => {
    let cancelled = false
    const token = localStorage.getItem('token') ?? ''

    const load = async () => {
      try {
        const data = await me(token)
        if (!cancelled) {
          setProfile(data)
        }
      } catch (err) {
        if (err instanceof ApiError && err.status === 401) {
          onSessionExpired()
          return
        }
        setError(err instanceof Error ? err.message : 'Cannot reach the identity service.')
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
