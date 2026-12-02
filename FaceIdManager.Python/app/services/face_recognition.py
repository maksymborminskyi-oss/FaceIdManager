from insightface.app import FaceAnalysis

class FaceRecognitionService:
    def __init__(self):
        self.app = FaceAnalysis(
            name="buffalo_l",
            providers=["CPUExecutionProvider"]
        )

        self.app.prepare(
            ctx_id=-1,
            det_size=(640, 640)
        )

    def get_faces(self, image):
        return self.app.get(image)