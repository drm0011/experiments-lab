import { useEffect, useState } from 'react'

type ServiceStatus = 'up' | 'down' | 'checking'

type ServiceHealth = {
  name: string
  url: string
  status: ServiceStatus
}

const SERVICES: ServiceHealth[] = [
  { name: 'identity', url: 'http://localhost:8091/health', status: 'checking' },
  { name: 'post', url: 'http://localhost:8092/health', status: 'checking' },
  { name: 'follow', url: 'http://localhost:8093/health', status: 'checking' },
  { name: 'timeline', url: 'http://localhost:8094/health', status: 'checking' },
]

function HealthOverview() {
  const [services, setServices] = useState<ServiceHealth[]>(SERVICES)
  const [lastChecked, setLastChecked] = useState<Date | null>(null)

  const check = async () => {
    const results = await Promise.all(
      SERVICES.map(async service => {
        const controller = new AbortController()
        const timer = setTimeout(() => controller.abort(), 3000)
        try {
          const response = await fetch(service.url, { signal: controller.signal })
          return { ...service, status: response.ok ? ('up' as ServiceStatus) : ('down' as ServiceStatus) }
        } catch {
          return { ...service, status: 'down' as ServiceStatus }
        } finally {
          clearTimeout(timer)
        }
      }),
    )
    setServices(results)
    setLastChecked(new Date())
  }

  useEffect(() => {
    check()
    const interval = setInterval(check, 5000)
    return () => clearInterval(interval)
  }, [])

  const upCount = services.filter(s => s.status === 'up').length

  return (
    <section className="card">
      <div className="health-summary">
        <h2 className="card-title">Services</h2>
        <span className="muted">
          {upCount}/{services.length} up
          {lastChecked ? ` · checked ${lastChecked.toLocaleTimeString()}` : ''}
        </span>
      </div>
      <ul className="health-list">
        {services.map(service => (
          <li key={service.name}>
            <span className={`dot dot-${service.status}`} />
            <span>{service.name}</span>
            <span className="muted">{service.url}</span>
          </li>
        ))}
      </ul>
      <button className="secondary" onClick={check}>Check now</button>
      <p className="muted small">
        RabbitMQ (localhost:15672) and Postgres (localhost:5433) run in Docker — stop any
        service container (docker stop x-clone-post-1) and watch its dot turn red while the rest stay green.
      </p>
    </section>
  )
}

export default HealthOverview
