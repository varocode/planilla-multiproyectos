import './App.css'
import { apiConfig } from './app/config'

function App() {
  return (
    <main className="app-shell">
      <header className="hero">
        <p className="eyebrow">MVP Bootstrap</p>
        <h1>Sistema Planilla de Ventas Multiproyectos</h1>
        <p className="subtitle">
          Frontend base en React + Vite listo para desarrollar modulos de ventas,
          verificacion y reportes.
        </p>
      </header>

      <section className="module-grid">
        <article>
          <h2>Ventas</h2>
          <p>Formulario base unico y validaciones del esquema canonico.</p>
        </article>
        <article>
          <h2>Verificacion</h2>
          <p>Cola de pendientes con acciones de aprobar, rechazar y correccion.</p>
        </article>
        <article>
          <h2>Reportes</h2>
          <p>Exportacion sensible con permisos por rol.</p>
        </article>
        <article>
          <h2>Dashboard</h2>
          <p>KPIs por proyecto y rango temporal.</p>
        </article>
      </section>

      <footer>
        <span>API Base URL: {apiConfig.baseUrl}</span>
      </footer>
    </main>
  )
}

export default App
