"""Détourage BiRefNet (local). python matte.py sortie_dossier image... -> <nom>.png (alpha)"""
import sys, os, numpy as np, cv2, onnxruntime as ort
_s = None
def matte(rgb):
    global _s
    if _s is None:
        o = ort.SessionOptions(); o.enable_cpu_mem_arena = False; o.intra_op_num_threads = int(os.environ.get('MATTE_THREADS', 6)); _s = ort.InferenceSession(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'models/birefnet-lite.onnx'), o, providers=['CPUExecutionProvider'])
    x = cv2.resize(rgb, (1024, 1024), interpolation=cv2.INTER_AREA).astype('f4')/255; x = ((x-[.485, .456, .406])/[.229, .224, .225]).astype('f4').transpose(2, 0, 1)[None]
    y = 1/(1+np.exp(-_s.run(None, {_s.get_inputs()[0].name: x})[-1][0, 0])); return cv2.resize(y.astype('f4'), (rgb.shape[1], rgb.shape[0]), interpolation=cv2.INTER_LINEAR)
if __name__ == '__main__':
    os.makedirs(sys.argv[1], exist_ok=True)
    for f in sys.argv[2:]:
        im = cv2.imdecode(np.fromfile(f, 'u1'), cv2.IMREAD_COLOR); a = matte(im[..., ::-1]); cv2.imwrite(f'{sys.argv[1]}/{os.path.splitext(os.path.basename(f))[0]}.png', np.dstack([im, (a*255).astype('u1')]))
