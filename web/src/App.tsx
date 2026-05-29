import { useEffect, useMemo, useState } from 'react'
import type { ReactNode } from 'react'
import {
  Activity,
  AlertTriangle,
  CheckCircle2,
  Cloud,
  Filter,
  Gauge,
  GitBranch,
  Plus,
  RefreshCw,
  ServerCog,
  ShieldCheck,
  TicketCheck,
} from 'lucide-react'
import './App.css'

type TicketPriority = 'Low' | 'Medium' | 'High' | 'Critical'
type TicketStatus = 'Open' | 'InProgress' | 'WaitingForCustomer' | 'Resolved' | 'Closed'
type TicketSource = 'Portal' | 'Email' | 'Monitoring' | 'Api'

type Tenant = {
  id: string
  name: string
  slug: string
  isActive: boolean
}

type TimelineEntry = {
  action: string
  actor: string
  note: string
  createdAt: string
}

type Ticket = {
  id: string
  tenantId: string
  title: string
  description: string
  priority: TicketPriority
  status: TicketStatus
  source: TicketSource
  requesterEmail: string
  assignedTo?: string
  createdAt: string
  updatedAt: string
  dueAt?: string
  resolvedAt?: string
  timeline: TimelineEntry[]
}

type Dashboard = {
  tenant: string
  totalTickets: number
  openTickets: number
  criticalTickets: number
  overdueTickets: number
  averageResolutionHours: number
  latestTickets: Ticket[]
}

type PagedResponse<T> = {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
}

type AuthSession = {
  accessToken: string
  tokenType: string
  expiresAt: string
  role: 'Admin' | 'Agent' | 'Viewer'
  tenantSlug: string
}

const apiBaseUrl = import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5080'

const demoTenants: Tenant[] = [
  { id: 'tenant-retail', name: 'Retail Cloud Operations', slug: 'retail-cloud', isActive: true },
  { id: 'tenant-fintech', name: 'Fintech Payments Squad', slug: 'fintech-payments', isActive: true },
]

const demoTickets: Ticket[] = [
  {
    id: 'TCK-001',
    tenantId: 'tenant-retail',
    title: 'Falha intermitente no webhook de pedidos',
    description: 'Retries do provedor estão duplicando eventos durante picos de venda.',
    priority: 'High',
    status: 'InProgress',
    source: 'Api',
    requesterEmail: 'ecommerce@retail.example',
    assignedTo: 'Lucas Abreu',
    createdAt: new Date(Date.now() - 1000 * 60 * 60 * 8).toISOString(),
    updatedAt: new Date(Date.now() - 1000 * 60 * 24).toISOString(),
    dueAt: new Date(Date.now() + 1000 * 60 * 60 * 16).toISOString(),
    timeline: [
      {
        action: 'Ticket aberto',
        actor: 'system',
        note: 'Evento recebido via API.',
        createdAt: new Date(Date.now() - 1000 * 60 * 60 * 8).toISOString(),
      },
      {
        action: 'Atendimento iniciado',
        actor: 'Lucas Abreu',
        note: 'Idempotencia adicionada ao backlog tecnico.',
        createdAt: new Date(Date.now() - 1000 * 60 * 60 * 6).toISOString(),
      },
    ],
  },
  {
    id: 'TCK-002',
    tenantId: 'tenant-retail',
    title: 'Criar perfil RBAC para auditoria fiscal',
    description: 'Financeiro precisa visualizar notas fiscais sem permissao de edicao.',
    priority: 'Medium',
    status: 'Open',
    source: 'Portal',
    requesterEmail: 'financeiro@retail.example',
    createdAt: new Date(Date.now() - 1000 * 60 * 60 * 20).toISOString(),
    updatedAt: new Date(Date.now() - 1000 * 60 * 60 * 20).toISOString(),
    dueAt: new Date(Date.now() + 1000 * 60 * 60 * 72).toISOString(),
    timeline: [
      {
        action: 'Ticket aberto',
        actor: 'system',
        note: 'Solicitacao enviada pelo portal.',
        createdAt: new Date(Date.now() - 1000 * 60 * 60 * 20).toISOString(),
      },
    ],
  },
  {
    id: 'TCK-003',
    tenantId: 'tenant-fintech',
    title: 'API de conciliacao acima do SLA',
    description: 'p95 passou de 700ms para 2.1s apos aumento de volume.',
    priority: 'Critical',
    status: 'InProgress',
    source: 'Monitoring',
    requesterEmail: 'ops@fintech.example',
    assignedTo: 'Lucas Abreu',
    createdAt: new Date(Date.now() - 1000 * 60 * 60 * 3).toISOString(),
    updatedAt: new Date(Date.now() - 1000 * 60 * 30).toISOString(),
    dueAt: new Date(Date.now() + 1000 * 60 * 60 * 4).toISOString(),
    timeline: [
      {
        action: 'Ticket aberto',
        actor: 'system',
        note: 'Alerta recebido do monitoramento.',
        createdAt: new Date(Date.now() - 1000 * 60 * 60 * 3).toISOString(),
      },
    ],
  },
]

function buildDemoDashboard(slug: string): Dashboard {
  const tenant = demoTenants.find((item) => item.slug === slug) ?? demoTenants[0]
  const tickets = demoTickets.filter((ticket) => ticket.tenantId === tenant.id)
  const now = Date.now()
  const resolved = tickets.filter((ticket) => ticket.resolvedAt)

  return {
    tenant: tenant.name,
    totalTickets: tickets.length,
    openTickets: tickets.filter((ticket) => ticket.status !== 'Resolved' && ticket.status !== 'Closed').length,
    criticalTickets: tickets.filter((ticket) => ticket.priority === 'Critical').length,
    overdueTickets: tickets.filter((ticket) => ticket.dueAt && Date.parse(ticket.dueAt) < now).length,
    averageResolutionHours:
      resolved.length === 0
        ? 0
        : resolved.reduce((sum, ticket) => sum + (Date.parse(ticket.resolvedAt!) - Date.parse(ticket.createdAt)) / 36e5, 0) /
          resolved.length,
    latestTickets: tickets,
  }
}

function App() {
  const [tenants, setTenants] = useState<Tenant[]>(demoTenants)
  const [tenantSlug, setTenantSlug] = useState(demoTenants[0].slug)
  const [dashboard, setDashboard] = useState<Dashboard>(buildDemoDashboard(demoTenants[0].slug))
  const [tickets, setTickets] = useState<Ticket[]>(demoTickets.filter((ticket) => ticket.tenantId === demoTenants[0].id))
  const [selectedId, setSelectedId] = useState<string>(demoTickets[0].id)
  const [query, setQuery] = useState('')
  const [status, setStatus] = useState<TicketStatus | 'All'>('All')
  const [isLoading, setIsLoading] = useState(false)
  const [isOfflineDemo, setIsOfflineDemo] = useState(true)
  const [authSession, setAuthSession] = useState<AuthSession | null>(null)
  const [apiTotalCount, setApiTotalCount] = useState<number | null>(null)
  const [draft, setDraft] = useState({
    title: 'Nova integracao de notas fiscais',
    requesterEmail: 'cliente@empresa.example',
    priority: 'High' as TicketPriority,
    description: 'Criar endpoint REST para receber eventos fiscais e registrar auditoria.',
  })

  const selectedTenant = tenants.find((tenant) => tenant.slug === tenantSlug) ?? tenants[0]

  async function authenticate(slug = tenantSlug) {
    const response = await fetch(`${apiBaseUrl}/api/auth/token`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({
        username: 'lucas.demo',
        password: 'CloudOpsDesk!2026',
        role: 'Admin',
        tenantSlug: slug,
      }),
    })

    if (!response.ok) {
      throw new Error('Authentication failed')
    }

    return (await response.json()) as AuthSession
  }

  function buildAuthHeaders(session: AuthSession) {
    return {
      Authorization: `${session.tokenType} ${session.accessToken}`,
    }
  }

  async function refresh(slug = tenantSlug) {
    setIsLoading(true)

    try {
      const session = await authenticate(slug)
      const ticketParams = new URLSearchParams({
        page: '1',
        pageSize: '50',
        sortBy: 'updatedAt',
        sortDirection: 'desc',
      })

      if (query.trim().length > 0) {
        ticketParams.set('query', query.trim())
      }

      if (status !== 'All') {
        ticketParams.set('status', status)
      }

      const [tenantResponse, dashboardResponse, ticketResponse] = await Promise.all([
        fetch(`${apiBaseUrl}/api/tenants`, { headers: buildAuthHeaders(session) }),
        fetch(`${apiBaseUrl}/api/tenants/${slug}/tickets/dashboard`, { headers: buildAuthHeaders(session) }),
        fetch(`${apiBaseUrl}/api/tenants/${slug}/tickets?${ticketParams}`, { headers: buildAuthHeaders(session) }),
      ])

      if (!tenantResponse.ok || !dashboardResponse.ok || !ticketResponse.ok) {
        throw new Error('API unavailable')
      }

      const [tenantData, dashboardData, ticketData] = await Promise.all([
        tenantResponse.json() as Promise<Tenant[]>,
        dashboardResponse.json() as Promise<Dashboard>,
        ticketResponse.json() as Promise<PagedResponse<Ticket>>,
      ])

      setTenants(tenantData)
      setDashboard(dashboardData)
      setTickets(ticketData.items)
      setSelectedId(ticketData.items[0]?.id ?? '')
      setAuthSession(session)
      setApiTotalCount(ticketData.totalCount)
      setIsOfflineDemo(false)
    } catch {
      const fallbackDashboard = buildDemoDashboard(slug)
      const tenant = demoTenants.find((item) => item.slug === slug) ?? demoTenants[0]
      const fallbackTickets = demoTickets.filter((ticket) => ticket.tenantId === tenant.id)

      setTenants(demoTenants)
      setDashboard(fallbackDashboard)
      setTickets(fallbackTickets)
      setSelectedId(fallbackTickets[0]?.id ?? '')
      setAuthSession(null)
      setApiTotalCount(null)
      setIsOfflineDemo(true)
    } finally {
      setIsLoading(false)
    }
  }

  useEffect(() => {
    refresh(tenantSlug)
  }, [tenantSlug, query, status])

  const filteredTickets = useMemo(() => {
    return tickets.filter((ticket) => {
      const matchesQuery =
        query.length === 0 ||
        ticket.title.toLowerCase().includes(query.toLowerCase()) ||
        ticket.requesterEmail.toLowerCase().includes(query.toLowerCase())
      const matchesStatus = status === 'All' || ticket.status === status

      return matchesQuery && matchesStatus
    })
  }, [query, status, tickets])

  const selectedTicket = tickets.find((ticket) => ticket.id === selectedId) ?? filteredTickets[0]

  async function createTicket(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault()

    const payload = {
      title: draft.title,
      description: draft.description,
      priority: draft.priority,
      source: 'Portal' as TicketSource,
      requesterEmail: draft.requesterEmail,
      dueAt: new Date(Date.now() + 1000 * 60 * 60 * 24).toISOString(),
      idempotencyKey: crypto.randomUUID(),
    }

    try {
      const session = authSession?.tenantSlug === tenantSlug ? authSession : await authenticate(tenantSlug)
      const response = await fetch(`${apiBaseUrl}/api/tenants/${tenantSlug}/tickets`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', ...buildAuthHeaders(session) },
        body: JSON.stringify(payload),
      })

      if (!response.ok) {
        throw new Error('Create failed')
      }

      await refresh(tenantSlug)
    } catch {
      const optimisticTicket: Ticket = {
        id: crypto.randomUUID(),
        tenantId: selectedTenant.id,
        status: 'Open',
        createdAt: new Date().toISOString(),
        updatedAt: new Date().toISOString(),
        timeline: [
          {
            action: 'Ticket aberto',
            actor: 'portal',
            note: 'Registro criado localmente para demonstracao.',
            createdAt: new Date().toISOString(),
          },
        ],
        ...payload,
      }

      setTickets((current) => [optimisticTicket, ...current])
      setSelectedId(optimisticTicket.id)
    }
  }

  async function resolveTicket(ticketId: string) {
    const ticket = tickets.find((item) => item.id === ticketId)

    if (!ticket) {
      return
    }

    try {
      const session = authSession?.tenantSlug === tenantSlug ? authSession : await authenticate(tenantSlug)
      await fetch(`${apiBaseUrl}/api/tenants/${tenantSlug}/tickets/${ticketId}/resolve`, {
        method: 'PUT',
        headers: { 'Content-Type': 'application/json', ...buildAuthHeaders(session) },
        body: JSON.stringify({ agent: 'Lucas Abreu', resolution: 'Correcao validada e publicada via pipeline.' }),
      })

      await refresh(tenantSlug)
    } catch {
      setTickets((current) =>
        current.map((item) =>
          item.id === ticketId
            ? {
                ...item,
                status: 'Resolved',
                resolvedAt: new Date().toISOString(),
                updatedAt: new Date().toISOString(),
                timeline: [
                  ...item.timeline,
                  {
                    action: 'Ticket resolvido',
                    actor: 'Lucas Abreu',
                    note: 'Correcao validada e publicada via pipeline.',
                    createdAt: new Date().toISOString(),
                  },
                ],
              }
            : item,
        ),
      )
    }
  }

  return (
    <main className="app-shell">
      <aside className="sidebar">
        <div className="brand">
          <span className="brand-mark">
            <Cloud size={22} />
          </span>
          <div>
            <strong>CloudOpsDesk</strong>
            <span>Service desk SaaS</span>
          </div>
        </div>

        <nav className="nav-list" aria-label="Primary navigation">
          <button className="nav-item active" type="button">
            <Gauge size={18} />
            Operacao
          </button>
          <button className="nav-item" type="button">
            <ServerCog size={18} />
            Infraestrutura
          </button>
          <button className="nav-item" type="button">
            <GitBranch size={18} />
            Pipelines
          </button>
          <button className="nav-item" type="button">
            <ShieldCheck size={18} />
            Auditoria
          </button>
        </nav>

        <div className="stack-box">
          <span>.NET 9</span>
          <span>React</span>
          <span>SQL Server</span>
          <span>JWT</span>
          <span>Redis</span>
          <span>RabbitMQ</span>
          <span>OpenTelemetry</span>
        </div>
      </aside>

      <section className="workspace">
        <header className="topbar">
          <div>
            <h1>{dashboard.tenant}</h1>
            <p>
              {isOfflineDemo ? 'Demo local' : `API conectada como ${authSession?.role ?? 'Admin'}`} · JWT · SLA backend · multi-tenant
            </p>
          </div>

          <div className="topbar-actions">
            <select value={tenantSlug} onChange={(event) => setTenantSlug(event.target.value)} aria-label="Tenant">
              {tenants.map((tenant) => (
                <option key={tenant.slug} value={tenant.slug}>
                  {tenant.name}
                </option>
              ))}
            </select>
            <button className="icon-button" type="button" onClick={() => refresh()} aria-label="Atualizar">
              <RefreshCw size={18} className={isLoading ? 'spin' : ''} />
            </button>
          </div>
        </header>

        <section className="metrics-grid" aria-label="Operational metrics">
          <Metric icon={<TicketCheck size={20} />} label="Tickets" value={dashboard.totalTickets} tone="blue" />
          <Metric icon={<Activity size={20} />} label="Em aberto" value={dashboard.openTickets} tone="green" />
          <Metric icon={<AlertTriangle size={20} />} label="Criticos" value={dashboard.criticalTickets} tone="red" />
          <Metric icon={<CheckCircle2 size={20} />} label="MTTR" value={`${dashboard.averageResolutionHours}h`} tone="amber" />
        </section>

        <section className="content-grid">
          <div className="panel ticket-panel">
            <div className="panel-header">
              <div>
                <h2>Fila de atendimento</h2>
                <p>{isOfflineDemo ? filteredTickets.length : apiTotalCount ?? filteredTickets.length} registros filtrados</p>
              </div>
              <Filter size={18} />
            </div>

            <div className="filters">
              <input
                value={query}
                onChange={(event) => setQuery(event.target.value)}
                placeholder="Buscar por titulo ou e-mail"
                aria-label="Buscar ticket"
              />
              <select value={status} onChange={(event) => setStatus(event.target.value as TicketStatus | 'All')} aria-label="Status">
                <option value="All">Todos</option>
                <option value="Open">Open</option>
                <option value="InProgress">InProgress</option>
                <option value="WaitingForCustomer">WaitingForCustomer</option>
                <option value="Resolved">Resolved</option>
              </select>
            </div>

            <div className="ticket-list">
              {filteredTickets.map((ticket) => (
                <button
                  className={`ticket-row ${ticket.id === selectedTicket?.id ? 'selected' : ''}`}
                  key={ticket.id}
                  type="button"
                  onClick={() => setSelectedId(ticket.id)}
                >
                  <span className={`priority-dot ${ticket.priority.toLowerCase()}`} />
                  <span>
                    <strong>{ticket.title}</strong>
                    <small>{ticket.requesterEmail}</small>
                  </span>
                  <StatusBadge status={ticket.status} />
                </button>
              ))}
            </div>
          </div>

          <aside className="detail-column">
            {selectedTicket && (
              <div className="panel detail-panel">
                <div className="panel-header">
                  <div>
                    <h2>{selectedTicket.title}</h2>
                    <p>{selectedTicket.requesterEmail}</p>
                  </div>
                  <StatusBadge status={selectedTicket.status} />
                </div>

                <p className="ticket-description">{selectedTicket.description}</p>

                <div className="detail-grid">
                  <span>Prioridade</span>
                  <strong>{selectedTicket.priority}</strong>
                  <span>Origem</span>
                  <strong>{selectedTicket.source}</strong>
                  <span>Responsavel</span>
                  <strong>{selectedTicket.assignedTo ?? 'Aguardando triagem'}</strong>
                </div>

                <div className="timeline">
                  {selectedTicket.timeline.map((entry) => (
                    <div className="timeline-entry" key={`${entry.action}-${entry.createdAt}`}>
                      <span />
                      <div>
                        <strong>{entry.action}</strong>
                        <p>{entry.note}</p>
                        <small>
                          {entry.actor} · {formatDate(entry.createdAt)}
                        </small>
                      </div>
                    </div>
                  ))}
                </div>

                <button className="primary-button" type="button" onClick={() => resolveTicket(selectedTicket.id)}>
                  <CheckCircle2 size={18} />
                  Resolver ticket
                </button>
              </div>
            )}

            <form className="panel create-panel" onSubmit={createTicket}>
              <div className="panel-header">
                <div>
                  <h2>Novo ticket</h2>
                  <p>Entrada pelo portal</p>
                </div>
                <Plus size={18} />
              </div>

              <label>
                Titulo
                <input value={draft.title} onChange={(event) => setDraft({ ...draft, title: event.target.value })} />
              </label>
              <label>
                Solicitante
                <input
                  value={draft.requesterEmail}
                  onChange={(event) => setDraft({ ...draft, requesterEmail: event.target.value })}
                />
              </label>
              <label>
                Prioridade
                <select
                  value={draft.priority}
                  onChange={(event) => setDraft({ ...draft, priority: event.target.value as TicketPriority })}
                >
                  <option value="Low">Low</option>
                  <option value="Medium">Medium</option>
                  <option value="High">High</option>
                  <option value="Critical">Critical</option>
                </select>
              </label>
              <label>
                Descricao
                <textarea
                  value={draft.description}
                  onChange={(event) => setDraft({ ...draft, description: event.target.value })}
                  rows={4}
                />
              </label>

              <button className="primary-button" type="submit">
                <Plus size={18} />
                Criar ticket
              </button>
            </form>
          </aside>
        </section>
      </section>
    </main>
  )
}

function Metric({
  icon,
  label,
  value,
  tone,
}: {
  icon: ReactNode
  label: string
  value: string | number
  tone: 'blue' | 'green' | 'red' | 'amber'
}) {
  return (
    <div className={`metric-card ${tone}`}>
      <span>{icon}</span>
      <div>
        <small>{label}</small>
        <strong>{value}</strong>
      </div>
    </div>
  )
}

function StatusBadge({ status }: { status: TicketStatus }) {
  return <span className={`status-badge ${status.toLowerCase()}`}>{status}</span>
}

function formatDate(value: string) {
  return new Intl.DateTimeFormat('pt-BR', {
    day: '2-digit',
    month: '2-digit',
    hour: '2-digit',
    minute: '2-digit',
  }).format(new Date(value))
}

export default App
