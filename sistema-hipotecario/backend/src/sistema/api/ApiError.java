package sistema.api;

/** Error de negocio con código HTTP asociado. */
public class ApiError extends RuntimeException {

    private final int status;

    public ApiError(int status, String mensaje) {
        super(mensaje);
        this.status = status;
    }

    public int status() {
        return status;
    }
}
