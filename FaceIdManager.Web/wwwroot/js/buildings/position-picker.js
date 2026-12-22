import * as THREE from 'three';
import { GLTFLoader } from 'three/addons/loaders/GLTFLoader.js';

const pickers = new WeakMap();

export async function initialize(container, modelUrl, initialX, initialZ, dotNetHelper) {
    if (!(container instanceof HTMLElement)) {
        throw new Error('Invalid position picker container.');
    }

    dispose(container);

    const scene = new THREE.Scene();
    scene.background = new THREE.Color(0x111827);

    const camera = new THREE.OrthographicCamera(
        -10, 10, 10, -10, 0.1, 10000
    );

    const renderer = new THREE.WebGLRenderer({
        antialias: true,
        alpha: false
    });

    renderer.setPixelRatio(Math.min(window.devicePixelRatio, 2));
    renderer.setSize(container.clientWidth, container.clientHeight);
    renderer.outputColorSpace = THREE.SRGBColorSpace;

    renderer.domElement.style.display = 'block';
    renderer.domElement.style.width = '100%';
    renderer.domElement.style.height = '100%';

    container.appendChild(renderer.domElement);

    scene.add(new THREE.AmbientLight(0xffffff, 2));

    const light = new THREE.DirectionalLight(0xffffff, 2);
    light.position.set(10, 20, 10);
    scene.add(light);

    const picker = {
        scene,
        camera,
        renderer,
        model: null,
        marker: null,
        dotNetHelper,
        accessPointTargets: [],
        sensorRadius: 0,
        hoveredAccessPoint: null,
        selectedAccessPoint: null,
        groundPlane: null,
        raycaster: new THREE.Raycaster(),
        pointer: new THREE.Vector2(),
        resizeObserver: null,
        onPointerDown: null,
        onPointerMove: null,
        isDisposed: false
    };

    pickers.set(container, picker);

    try {
        const gltf = await new GLTFLoader().loadAsync(modelUrl);

        if (picker.isDisposed) {
            return;
        }

        picker.model = gltf.scene;
        scene.add(picker.model);
        picker.model.updateMatrixWorld(true);

        const bounds = new THREE.Box3().setFromObject(picker.model);
        const size = bounds.getSize(new THREE.Vector3());
        const center = bounds.getCenter(new THREE.Vector3());

        const maxDimension = Math.max(size.x, size.z);

        if (!Number.isFinite(maxDimension) || maxDimension <= 0) {
            throw new Error('GLB model has invalid dimensions.');
        }

        picker.sensorRadius = maxDimension * 0.04;
        picker.groundPlane = new THREE.Plane(
            new THREE.Vector3(0, 1, 0),
            -center.y
        );

        // Находим все узлы, размеченные как точки доступа.
        picker.model.traverse((node) => {
            const metadata = node.userData;

            if (
                metadata?.fim_type?.toLowerCase() !== 'access_point' ||
                !metadata.fim_code
            ) {
                return;
            }

            const worldPosition = node.getWorldPosition(
                new THREE.Vector3()
            );

            picker.accessPointTargets.push({
                node,
                code: metadata.fim_code,
                position: worldPosition
            });

            // Визуализация сенсорной зоны.
            const zone = new THREE.Mesh(
                new THREE.CircleGeometry(picker.sensorRadius, 48),
                new THREE.MeshBasicMaterial({
                    color: 0x84cc16,
                    transparent: true,
                    opacity: 0.16,
                    depthTest: false,
                    side: THREE.DoubleSide
                })
            );

            zone.rotation.x = -Math.PI / 2;
            zone.position.set(
                worldPosition.x,
                bounds.max.y + maxDimension * 0.015,
                worldPosition.z
            );
            zone.renderOrder = 900;

            scene.add(zone);
        });

        console.log('[PositionPicker] Model dimensions:', size);
        console.log('[PositionPicker] Sensor radius:', picker.sensorRadius);
        console.table(picker.accessPointTargets.map(target => ({
            nodeName: target.node.name,
            code: target.code,
            x: target.position.x,
            y: target.position.y,
            z: target.position.z
        })));

        const aspect = container.clientWidth / container.clientHeight;
        const viewSize = maxDimension * 1.15;

        camera.left = -viewSize * aspect / 2;
        camera.right = viewSize * aspect / 2;
        camera.top = viewSize / 2;
        camera.bottom = -viewSize / 2;

        camera.position.set(center.x, bounds.max.y + maxDimension * 2, center.z);
        camera.up.set(0, 0, -1);
        camera.lookAt(center.x, center.y, center.z);
        camera.near = 0.1;
        camera.far = maxDimension * 10;
        camera.updateProjectionMatrix();

        const markerGeometry = new THREE.SphereGeometry(maxDimension * 0.012, 20, 20);
        const markerMaterial = new THREE.MeshBasicMaterial({
            color: 0xef4444,
            depthTest: false
        });

        picker.marker = new THREE.Mesh(markerGeometry, markerMaterial);
        picker.marker.visible = false;
        picker.marker.renderOrder = 1000;
        scene.add(picker.marker);

        if (initialX !== null && initialZ !== null) {
            picker.marker.position.set(
                initialX,
                bounds.max.y + maxDimension * 0.02,
                initialZ
            );
            picker.marker.visible = true;
        }

        const updatePointerPosition = (event) => {
            // После выбора объекта запрещаем перемещение маркера.
            if (picker.selectedAccessPoint) {
                return true;
            }

            const rect = renderer.domElement.getBoundingClientRect();

            picker.pointer.set(
                ((event.clientX - rect.left) / rect.width) * 2 - 1,
                -((event.clientY - rect.top) / rect.height) * 2 + 1
            );

            picker.raycaster.setFromCamera(picker.pointer, camera);

            const pointerPosition = new THREE.Vector3();

            if (!picker.raycaster.ray.intersectPlane(
                picker.groundPlane,
                pointerPosition
            )) {
                picker.hoveredAccessPoint = null;
                return false;
            }

            picker.marker.position.set(
                pointerPosition.x,
                bounds.max.y + maxDimension * 0.025,
                pointerPosition.z
            );

            picker.marker.visible = true;

            let nearestTarget = null;
            let nearestDistance = Infinity;

            for (const target of picker.accessPointTargets) {
                const dx = pointerPosition.x - target.position.x;
                const dz = pointerPosition.z - target.position.z;
                const distance = Math.sqrt(dx * dx + dz * dz);

                if (
                    distance <= picker.sensorRadius &&
                    distance < nearestDistance
                ) {
                    nearestTarget = target;
                    nearestDistance = distance;
                }
            }

            picker.hoveredAccessPoint = nearestTarget;

            picker.marker.material.color.set(
                nearestTarget ? 0xa3e635 : 0xef4444
            );

            return true;
        };

        picker.onPointerMove = async (event) => {
            // Если объект уже выбран, игнорируем движение мыши.
            if (picker.selectedAccessPoint) {
                return;
            }

            const previousTarget = picker.hoveredAccessPoint;

            updatePointerPosition(event);

            const target = picker.hoveredAccessPoint;

            if (previousTarget?.node === target?.node) {
                return;
            }

            await picker.dotNetHelper.invokeMethodAsync(
                'OnModelObjectHover',
                target?.node.name ?? null,
                target?.code ?? null
            );
        };

        picker.onPointerDown = async (event) => {
            if (event.button !== 0) {
                return;
            }

            // Разрешаем изменить выбор повторным нажатием.
            picker.selectedAccessPoint = null;

            updatePointerPosition(event);

            const target = picker.hoveredAccessPoint;

            if (!target) {
                await picker.dotNetHelper.invokeMethodAsync(
                    'OnModelObjectSelected',
                    null,
                    null,
                    0,
                    0
                );

                return;
            }

            // Закрепляем выбранный объект.
            picker.selectedAccessPoint = target;

            // Перемещаем маркер точно на выбранный объект.
            picker.marker.position.set(
                target.position.x,
                bounds.max.y + maxDimension * 0.025,
                target.position.z
            );

            picker.marker.visible = true;
            picker.marker.material.color.set(0xa3e635);

            await picker.dotNetHelper.invokeMethodAsync(
                'OnModelObjectSelected',
                target.node.name,
                target.code,
                target.position.x,
                target.position.z
            );
        };

        renderer.domElement.addEventListener(
            'pointermove',
            picker.onPointerMove
        );

        renderer.domElement.addEventListener(
            'pointerdown',
            picker.onPointerDown
        );

        picker.resizeObserver = new ResizeObserver(() => {
            const width = container.clientWidth;
            const height = container.clientHeight;

            if (width <= 0 || height <= 0) {
                return;
            }

            const currentAspect = width / height;
            const currentViewSize = maxDimension * 1.15;

            camera.left = -currentViewSize * currentAspect / 2;
            camera.right = currentViewSize * currentAspect / 2;
            camera.top = currentViewSize / 2;
            camera.bottom = -currentViewSize / 2;
            camera.updateProjectionMatrix();

            renderer.setSize(width, height);
        });

        picker.resizeObserver.observe(container);

        renderer.setAnimationLoop(() => {
            renderer.render(scene, camera);
        });
    }
    catch (error) {
        dispose(container);
        throw error;
    }
}

export function dispose(container) {
    const picker = pickers.get(container);

    if (!picker) {
        return;
    }

    picker.isDisposed = true;
    picker.renderer.setAnimationLoop(null);

    if (picker.onPointerMove) {
        picker.renderer.domElement.removeEventListener(
            'pointermove',
            picker.onPointerMove
        );
    }

    if (picker.onPointerDown) {
        picker.renderer.domElement.removeEventListener(
            'pointerdown',
            picker.onPointerDown
        );
    }

    picker.resizeObserver?.disconnect();

    picker.scene.traverse((object) => {
        object.geometry?.dispose();

        if (object.material) {
            const materials = Array.isArray(object.material)
                ? object.material
                : [object.material];

            for (const material of materials) {
                material.dispose();
            }
        }
    });

    picker.renderer.dispose();
    picker.renderer.forceContextLoss();
    picker.renderer.domElement.remove();

    pickers.delete(container);
}
