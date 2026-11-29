import { useState } from 'react'
import { Escudo } from '../componentes/Escudo'
import type { Calendario as CalendarioDto } from '../nucleo/contrato'
import { textos } from '../textos'

function formatarEtapa(etapa: string): string {
  const volta = etapa.endsWith(' (volta)')
  const base = volta ? etapa.slice(0, -' (volta)'.length) : etapa
  const traduzida = textos.copa.fases[base] ?? base
  return volta ? `${traduzida} (volta)` : traduzida
}

interface Props {
  calendario: CalendarioDto
}

type Filtro = 'todos' | 'proximos' | 'disputados'

export function Calendario({ calendario }: Props) {
  const [filtro, setFiltro] = useState<Filtro>('todos')

  const lista = calendario.jogos.filter((j) =>
    filtro === 'proximos' ? !j.disputado : filtro === 'disputados' ? j.disputado : true,
  )

  return (
    <>
      <header className="cabecalho cabecalho-com-acoes">
        <div>
          <h1>Calendário {calendario.ano}</h1>
          <p className="secundario">
            {calendario.clubeNome} · {calendario.jogos.length} jogos na temporada
          </p>
        </div>
        <div className="sub-abas" role="tablist" aria-label="Filtro do calendário">
          <button
            type="button"
            role="tab"
            aria-selected={filtro === 'todos'}
            className={`pilula ${filtro === 'todos' ? 'pilula-ativa' : ''}`}
            onClick={() => setFiltro('todos')}
          >
            Todos
          </button>
          <button
            type="button"
            role="tab"
            aria-selected={filtro === 'proximos'}
            className={`pilula ${filtro === 'proximos' ? 'pilula-ativa' : ''}`}
            onClick={() => setFiltro('proximos')}
          >
            Próximos
          </button>
          <button
            type="button"
            role="tab"
            aria-selected={filtro === 'disputados'}
            className={`pilula ${filtro === 'disputados' ? 'pilula-ativa' : ''}`}
            onClick={() => setFiltro('disputados')}
          >
            Disputados
          </button>
        </div>
      </header>

      <section className="cartao">
        <h2>Jogos da temporada</h2>
        {lista.length === 0 ? (
          <p className="secundario">Nenhum jogo neste filtro.</p>
        ) : (
          <div className="tabela-envoltorio">
            <table className="tabela">
              <thead>
                <tr>
                  <th>Etapa</th>
                  <th>Competição</th>
                  <th>Mando</th>
                  <th>Adversário</th>
                  <th className="num">Placar</th>
                </tr>
              </thead>
              <tbody>
                {lista.map((j, idx) => {
                  const res =
                    !j.disputado || j.golsPro === undefined || j.golsContra === undefined
                      ? undefined
                      : j.golsPro > j.golsContra
                        ? 'vitoria'
                        : j.golsPro === j.golsContra
                          ? 'empate'
                          : 'derrota'
                  return (
                    <tr key={`${j.competicao}-${j.etapa}-${idx}`} className={j.proximo ? 'minha-linha' : undefined}>
                      <td>
                        {formatarEtapa(j.etapa)}
                        {j.proximo && <span className="selo" style={{ marginLeft: 6 }}>Próx</span>}
                      </td>
                      <td>{j.competicao}</td>
                      <td>{j.emCasa ? 'Casa' : 'Fora'}</td>
                      <td>
                        <span className="time-tabela">
                          <Escudo corPrimaria={j.corPrimaria} corSecundaria={j.corSecundaria} />
                          {j.adversarioNome}
                        </span>
                      </td>
                      <td className="num">
                        {res ? (
                          <span className={`resultado resultado-${res}`}>
                            {j.golsPro} × {j.golsContra}
                          </span>
                        ) : (
                          '–'
                        )}
                      </td>
                    </tr>
                  )
                })}
              </tbody>
            </table>
          </div>
        )}
      </section>
    </>
  )
}
