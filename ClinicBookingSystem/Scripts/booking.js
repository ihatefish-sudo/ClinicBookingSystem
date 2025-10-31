$(document).ready(function () {
    var selectedSlot = null;

    $(".time-slot").on("click", function () {
        if ($(this).prop("disabled")) return;

        $(".time-slot").removeClass("btn-success").addClass("btn-outline-secondary");
        $(this).removeClass("btn-outline-secondary").addClass("btn-success");
        selectedSlot = $(this).data("slot");
        $("#selectedSlot").val(selectedSlot);
    });

    $("#doctorSelect, #appointmentDate").on("change", function () {
        var doctorId = $("#doctorSelect").val();
        var date = $("#appointmentDate").val();

        if (doctorId && date) {
            $.getJSON("/Booking/GetUnavailableSlots", { doctorId: doctorId, date: date }, function (data) {
                $(".time-slot").prop("disabled", false)
                    .removeClass("btn-secondary disabled")
                    .addClass("btn-outline-secondary");

                $.each(data, function (i, slot) {
                    var btn = $(".time-slot[data-slot='" + slot + "']");
                    btn.prop("disabled", true)
                        .removeClass("btn-outline-secondary")
                        .addClass("btn-secondary disabled");
                });
            });
        }
    });
});
