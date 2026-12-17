import { FormEvent, useState } from 'react'
import { ApiError, createPost } from '../api'

function Composer({ onPosted }: { onPosted: () => void }) {
  const [content, setContent] = useState('')
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  const remaining = 280 - content.length

  const handleSubmit = async (event: FormEvent) => {
    event.preventDefault()
    setError('')
    setBusy(true)
    try {
      const token = localStorage.getItem('token') ?? ''
      await createPost(content, token)
      setContent('')
      onPosted()
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Cannot reach the post service.')
    } finally {
      setBusy(false)
    }
  }

  return (
    <form className="card" onSubmit={handleSubmit}>
      <label>
        What&apos;s happening?
        <textarea
          value={content}
          maxLength={280}
          rows={3}
          onChange={e => setContent(e.target.value)}
          placeholder="Share something…"
        />
      </label>
      <div className="composer-footer">
        <span className={remaining < 20 ? 'counter low' : 'counter'}>{remaining}</span>
        <button type="submit" disabled={busy || content.trim().length === 0}>
          {busy ? 'Posting…' : 'Post'}
        </button>
      </div>
      {error && <p className="error">{error}</p>}
    </form>
  )
}

export default Composer
