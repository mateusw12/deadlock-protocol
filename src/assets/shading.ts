import { Color, Vector3, type Material, type MeshStandardMaterial, type WebGLProgramParametersWithUniforms } from 'three';

/** Valores compartilhados por todos os materiais da fase. */
export const lightUniforms = { uLmRange: { value: 1 }, uSpecScale: { value: 1 }, uFill: { value: new Color(0, 0, 0) } };

const SPEC = /* glsl */ `
  #if defined( USE_ENVMAP ) && defined( RE_IndirectSpecular )
    float specOcc = clamp( dot( bakedIrr, vec3( 0.2126, 0.7152, 0.0722 ) ) * uSpecScale, 0.0, 1.0 );
    radiance += getIBLRadiance( geometryViewDir, geometryNormal, material.roughness ) * specOcc;
  #endif
`;

function inject(sh: WebGLProgramParametersWithUniforms, decl: string, irr: string): void {
  Object.assign(sh.uniforms, lightUniforms);
  sh.fragmentShader = sh.fragmentShader
    .replace('#include <common>', `#include <common>\nuniform float uLmRange;\nuniform float uSpecScale;\nuniform vec3 uFill;\n${decl}`)
    .replace('#include <lights_fragment_maps>', `vec3 bakedIrr = vec3( 0.0 );\n${irr}\nbakedIrr += uFill;\n#if defined( RE_IndirectDiffuse )\n irradiance += bakedIrr;\n#endif\n${SPEC}`);
}

/** Superfícies da fase: GI vem do atlas pré-calculado; reflexo do HDRI atenuado onde é escuro. */
export function litMaterial(m: MeshStandardMaterial): MeshStandardMaterial {
  m.onBeforeCompile = (sh) => inject(sh, '', 'vec3 lmT = texture2D( lightMap, vLightMapUv ).rgb;\nbakedIrr = lmT * lmT * uLmRange * PI;');
  m.customProgramCacheKey = () => 'lit';
  return m;
}

/** Objetos instanciados: ambiente por instância (cima, lados, baixo). */
export function propMaterial(m: MeshStandardMaterial): MeshStandardMaterial {
  m.onBeforeCompile = (sh) => {
    inject(sh, 'varying vec3 vAmb;', 'bakedIrr = vAmb;');
    sh.vertexShader = sh.vertexShader.replace('#include <common>', '#include <common>\nattribute vec3 aUp;\nattribute vec3 aSide;\nattribute vec3 aDown;\nvarying vec3 vAmb;')
      .replace('#include <fog_vertex>', `#include <fog_vertex>
        vec3 nW = inverseTransformDirection( transformedNormal, viewMatrix );
        vAmb = nW.y > 0.0 ? mix( aSide, aUp, nW.y * nW.y ) : mix( aSide, aDown, nW.y * nW.y );`);
  };
  m.customProgramCacheKey = () => 'prop';
  return m;
}

/** Cubo ambiente: irradiância em +x -x +y -y +z -z. */
export class AmbientCube {
  readonly value = Array.from({ length: 6 }, () => new Vector3(0.6, 0.6, 0.6));
  set(target: readonly Vector3[], k: number): void { this.value.forEach((v, i) => v.lerp(target[i]!, k)); }
}

/** Personagens, armas e objetos móveis. */
export function dynamicMaterial<T extends MeshStandardMaterial>(m: T, cube: AmbientCube, boost = 1): T {
  m.onBeforeCompile = (sh) => {
    inject(sh, 'uniform vec3 uAmb[6];\nuniform float uBoost;', `vec3 nW = inverseTransformDirection( geometryNormal, viewMatrix );
      vec3 n2 = nW * nW;
      bakedIrr = uBoost * ( n2.x * ( nW.x > 0.0 ? uAmb[0] : uAmb[1] ) + n2.y * ( nW.y > 0.0 ? uAmb[2] : uAmb[3] ) + n2.z * ( nW.z > 0.0 ? uAmb[4] : uAmb[5] ) );`);
    sh.uniforms.uAmb = { value: cube.value };
    sh.uniforms.uBoost = { value: boost };
  };
  m.customProgramCacheKey = () => 'dyn';
  return m;
}

export const isStandard = (m: Material): m is MeshStandardMaterial => (m as MeshStandardMaterial).isMeshStandardMaterial === true;
export const tmpColor = new Color();
