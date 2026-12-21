// Immagini del banner e del profilo (punti 5 e 7, RF-31).
import { describe, expect, it } from 'vitest'
import { checkImageFile, clampPosition, fitSize, imagePath } from './immagini'

describe('checkImageFile', () => {
  it('solo JPG, PNG o WebP', () => {
    expect(checkImageFile({ type: 'image/gif', size: 10 }, 10)).toBe('Usa un file JPG, PNG o WebP.')
    expect(checkImageFile({ type: 'image/png', size: 10 }, 10)).toBeNull()
  })
  it('entro il limite di MB', () => {
    expect(checkImageFile({ type: 'image/jpeg', size: 5 * 1024 * 1024 + 1 }, 5)).toMatch(/supera 5 MB/)
    expect(checkImageFile({ type: 'image/jpeg', size: 5 * 1024 * 1024 }, 5)).toBeNull()
  })
})

describe('imagePath', () => {
  it('cartella, id ed estensione', () => {
    expect(imagePath('classe-1', 'image/webp', 'abc')).toBe('classe-1/abc.webp')
    expect(imagePath('io', 'image/jpeg', 'x')).toBe('io/x.jpg')
  })
})

describe('fitSize', () => {
  it('rimpicciolisce senza deformare', () => {
    expect(fitSize(4000, 2000, 1600)).toEqual({ w: 1600, h: 800 })
  })
  it('non ingrandisce', () => {
    expect(fitSize(300, 200, 1600)).toEqual({ w: 300, h: 200 })
  })
})

describe('clampPosition', () => {
  it('da 0 a 100', () => {
    expect(clampPosition(-5)).toBe(0)
    expect(clampPosition(130)).toBe(100)
    expect(clampPosition(Number.NaN)).toBe(50)
  })
})
