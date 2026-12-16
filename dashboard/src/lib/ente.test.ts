// Test delle regole sugli enti (RF-36).
import { describe, expect, it } from 'vitest'
import { ALL_ORGS, NO_ORG, coursesForOrg, trainerInScope, validSelection, validateOrgName, type Organization } from './ente'

const orgs: Organization[] = [{ id: 'e1', name: 'Poliba', courseIds: ['antincendio-livello-1'] }]
const trainerOrgs = new Map<string, string | null>([
  ['t1', 'e1'],
  ['t2', null],
])

describe('RF-36: filtro per ente', () => {
  it('tutti gli enti mostra ogni formatore', () => {
    expect(trainerInScope('t1', ALL_ORGS, trainerOrgs)).toBe(true)
    expect(trainerInScope('t2', ALL_ORGS, trainerOrgs)).toBe(true)
  })
  it('un ente mostra solo i suoi formatori', () => {
    expect(trainerInScope('t1', 'e1', trainerOrgs)).toBe(true)
    expect(trainerInScope('t2', 'e1', trainerOrgs)).toBe(false)
    expect(trainerInScope(null, 'e1', trainerOrgs)).toBe(false)
  })
  it('"senza ente" mostra i formatori senza ente', () => {
    expect(trainerInScope('t2', NO_ORG, trainerOrgs)).toBe(true)
    expect(trainerInScope('t1', NO_ORG, trainerOrgs)).toBe(false)
  })
  it('un filtro salvato di un ente cancellato torna a tutti', () => {
    expect(validSelection('e1', orgs)).toBe('e1')
    expect(validSelection('cancellato', orgs)).toBe(ALL_ORGS)
    expect(validSelection(NO_ORG, orgs)).toBe(NO_ORG)
    expect(validSelection(null, orgs)).toBe(ALL_ORGS)
  })
})

describe('RF-36: nome e corsi dell\'ente', () => {
  it('nome obbligatorio, corto e unico', () => {
    expect(validateOrgName('  ', orgs)).not.toBeNull()
    expect(validateOrgName('x'.repeat(81), orgs)).not.toBeNull()
    expect(validateOrgName(' poliba ', orgs)).not.toBeNull()
    expect(validateOrgName('Poliba', orgs, 'e1')).toBeNull()
    expect(validateOrgName('Logistica Bianchi', orgs)).toBeNull()
  })
  it('il formatore vede solo i corsi offerti, o tutti se l\'ente non ha scelto', () => {
    const all = [{ courseId: 'antincendio-livello-1' }, { courseId: 'antincendio-livello-2' }]
    expect(coursesForOrg(all, ['antincendio-livello-1'])).toEqual([{ courseId: 'antincendio-livello-1' }])
    expect(coursesForOrg(all, [])).toEqual(all)
  })
})
