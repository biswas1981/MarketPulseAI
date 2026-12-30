type PlaceholderPageProps = {
  title: string
  description: string
}

export default function PlaceholderPage({ title, description }: PlaceholderPageProps) {
  return (
    <>
      <header className="hero">
        <div>
          <p className="eyebrow">Coming soon</p>
          <h1>{title}</h1>
          <p className="lede">{description}</p>
        </div>
      </header>

      <section className="card">
        <p>
          This section is part of the Prompt 2 navigation shell. Functionality will be delivered in
          later prompts while the API foundations, safety guards, and health checks remain active on
          the Overview page.
        </p>
      </section>
    </>
  )
}