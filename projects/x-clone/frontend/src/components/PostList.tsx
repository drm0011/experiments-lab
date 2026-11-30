import { useEffect, useState } from 'react'
import { listPosts } from '../api'
import { PostResponse } from '../types'

function PostList({ refreshKey }: { refreshKey: number }) {
  const [posts, setPosts] = useState<PostResponse[]>([])
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(true)

  useEffect(() => {
    let cancelled = false
    const token = localStorage.getItem('token') ?? ''
    setLoading(true)

    listPosts(token)
      .then(data => {
        if (!cancelled) {
          setPosts(data)
          setError('')
        }
      })
      .catch((err: Error) => {
        if (!cancelled) {
          setError(err.message)
        }
      })
      .finally(() => {
        if (!cancelled) {
          setLoading(false)
        }
      })

    return () => {
      cancelled = true
    }
  }, [refreshKey])

  if (error) {
    return <p className="error">{error}</p>
  }

  if (loading) {
    return <p className="muted">Loading posts…</p>
  }

  if (posts.length === 0) {
    return <p className="muted">No posts yet — write your first one above.</p>
  }

  return (
    <ul className="post-list">
      {posts.map(post => (
        <li key={post.id}>
          <p>{post.content}</p>
          <span className="muted small">{new Date(post.createdAt).toLocaleString()}</span>
        </li>
      ))}
    </ul>
  )
}

export default PostList
